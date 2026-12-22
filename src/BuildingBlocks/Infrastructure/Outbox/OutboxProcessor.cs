using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Text.Json;

namespace BuildingBlocks.Infrastructure.Outbox
{
    /// <summary>Outbox'taki tür adını .NET tipine çevirir; yalnız kayıtlı Contracts assembly'lerindeki olaylar bilinir.</summary>
    public class IntegrationEventRegistry(params Assembly[] assemblies)
    {
        private readonly Dictionary<string, Type> _types = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsAbstract: false, IsInterface: false } && t.IsAssignableTo(typeof(IIntegrationEvent)))
            .ToDictionary(t => t.FullName!);

        public Type Resolve(string typeName) =>
            _types.TryGetValue(typeName, out var type)
                ? type
                : throw new InvalidOperationException($"Bilinmeyen integration event: {typeName}");
    }

    /// <summary>
    /// Bir modülün outbox'ını işler. Satırlar FOR UPDATE SKIP LOCKED ile alınır; iki işleyici aynı anda
    /// çalışsa da aynı mesajı almaz.
    /// </summary>
    public class OutboxProcessor<TContext>(
        TContext context,
        IServiceScopeFactory scopeFactory,
        IntegrationEventRegistry registry,
        ILogger<OutboxProcessor<TContext>> logger) where TContext : ModuleDbContext
    {
        private const int BatchSize = 20;

        public async Task<int> ProcessAsync(CancellationToken cancellationToken = default)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            var sql = $"""
                SELECT * FROM "{context.Schema}"."OutboxMessages"
                WHERE "ProcessedAt" IS NULL AND "Attempts" < {OutboxMessage.MaxAttempts}
                  AND ("NextAttemptAt" IS NULL OR "NextAttemptAt" <= now())
                ORDER BY "OccurredAt" LIMIT {BatchSize} FOR UPDATE SKIP LOCKED
                """;
            var messages = await context.Set<OutboxMessage>().FromSqlRaw(sql).ToListAsync(cancellationToken);

            foreach (var message in messages)
            {
                try
                {
                    var integrationEvent = JsonSerializer.Deserialize(message.Payload, registry.Resolve(message.Type))!;

                    // Her mesaj kendi scope'unda ve kendi firması adına işlenir.
                    await using var scope = scopeFactory.CreateAsyncScope();
                    scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Use(message.TenantId);
                    await scope.ServiceProvider.GetRequiredService<IPublisher>().Publish(integrationEvent, cancellationToken);
                    message.MarkProcessed();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Outbox mesajı işlenemedi. Id: {MessageId}, Tür: {Type}", message.Id, message.Type);
                    message.MarkFailed(ex.Message);
                }
            }

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return messages.Count;
        }
    }
}
