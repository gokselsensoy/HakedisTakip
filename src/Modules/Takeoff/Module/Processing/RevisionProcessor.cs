using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Ifc;
using Modules.Takeoff.Persistence;

namespace Modules.Takeoff.Processing;

/// <summary>
/// Sıradaki revizyonu okur. Satır FOR UPDATE SKIP LOCKED ile alınır; iki uygulama aynı anda çalışsa da aynı revizyonu almaz.
/// Okurken kapanan programın yarım bıraktığı iş, süresi dolunca yeniden alınır.
/// </summary>
public class RevisionProcessor(IServiceScopeFactory scopes, ILogger<RevisionProcessor> logger)
{
    private const int MaxAttempts = 3;
    private const string Lease = "30 minutes"; // geometri servisinin zaman aşımından uzun olmalı

    private record Claimed(Guid Id, Guid TenantId);

    /// <returns>Sırada iş yoksa false.</returns>
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        if (await ClaimAsync(cancellationToken) is not { } claimed) return false;
        try
        {
            await using var scope = ScopeFor(claimed.TenantId);
            await ReadAsync(scope.ServiceProvider, claimed.Id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Program kapanıyor: iş hemen sıraya döner, süresinin dolması beklenmez.
            await UpdateAsync(claimed, r => r.Requeue(), CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Model revizyonu okunamadı: {RevisionId}", claimed.Id);
            var message = ex is InvalidIfcException ? ex.Message : "Model okunurken beklenmeyen bir hata oluştu. Yeniden okutmayı deneyin.";
            await UpdateAsync(claimed, r => r.Fail(message), CancellationToken.None);
        }
        return true;
    }

    private async Task<Claimed?> ClaimAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TakeoffDbContext>();
        var table = $"\"{TakeoffDbContext.SchemaName}\".\"ModelRevisions\"";

        // Defalarca yarım kalan iş (ör. belleği aşan model) sonsuza kadar denenmesin.
        var expire = $"""
            UPDATE {table} SET "Status" = 'Failed', "Error" = 'Model okunurken program birkaç kez kapandı; dosya çok büyük olabilir.'
            WHERE "Status" = 'Reading' AND "ReadingStartedAt" < now() - interval '{Lease}' AND "Attempts" >= {MaxAttempts}
            """;
        var claim = $"""
            UPDATE {table} SET "Status" = 'Reading', "Attempts" = "Attempts" + 1, "ReadingStartedAt" = now()
            WHERE "Id" = (
                SELECT "Id" FROM {table}
                WHERE NOT "IsDeleted" AND ("Status" = 'Queued' OR ("Status" = 'Reading' AND "ReadingStartedAt" < now() - interval '{Lease}'))
                ORDER BY "CreatedAt" LIMIT 1 FOR UPDATE SKIP LOCKED)
            RETURNING "Id", "TenantId"
            """;
        await context.Database.ExecuteSqlRawAsync(expire, cancellationToken);
        return (await context.Database.SqlQueryRaw<Claimed>(claim).ToListAsync(cancellationToken)).SingleOrDefault();
    }

    private async Task ReadAsync(IServiceProvider services, Guid revisionId, CancellationToken cancellationToken)
    {
        var context = services.GetRequiredService<TakeoffDbContext>();
        var files = services.GetRequiredService<IFileStorage>();
        var analyzer = services.GetRequiredService<IGeometryAnalyzer>();
        var revision = await context.Revisions.FirstAsync(r => r.Id == revisionId, cancellationToken);

        // Önce servis çağrılır; okuma ile aynı anda çalışırsa iki süreç birden modeli bellekte tutardı.
        var (geometryStatus, geometryError, analysis) = await AnalyzeAsync(analyzer, files, revision, cancellationToken);
        IfcContent content;
        await using (var file = await files.OpenAsync(revision.StorageKey, cancellationToken))
            content = await Task.Run(() => IfcReader.Read(file), cancellationToken);

        var geometry = analysis?.Elements.ToDictionary(e => e.GlobalId, e => e.ToGeometry());
        foreach (var element in content.Elements)
            element.Attach(revision.Id, geometry?.GetValueOrDefault(element.GlobalId));

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Elements.Where(e => e.RevisionId == revision.Id).ExecuteDeleteAsync(cancellationToken); // yeniden okutma
        context.Elements.AddRange(content.Elements);
        revision.Complete(content.Schema, content.Elements.Count, geometryStatus, geometryError, analysis?.Readiness);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Geometri isteğe bağlıdır: servis kapalı veya hatalıysa revizyon modeldeki miktarlarla kullanılabilir kalır.</summary>
    private async Task<(GeometryStatus, string?, WorkerAnalysis?)> AnalyzeAsync(
        IGeometryAnalyzer analyzer, IFileStorage files, ModelRevision revision, CancellationToken cancellationToken)
    {
        try
        {
            await using var file = await files.OpenAsync(revision.StorageKey, cancellationToken);
            var analysis = await analyzer.AnalyzeAsync(file, cancellationToken);
            return (analysis is null ? GeometryStatus.NotConfigured : GeometryStatus.Done, null, analysis);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Geometri servisi {RevisionId} revizyonunu işleyemedi", revision.Id);
            return (GeometryStatus.Failed, "Geometri servisi yanıt vermedi veya modeli işleyemedi.", null);
        }
    }

    private async Task UpdateAsync(Claimed claimed, Action<ModelRevision> update, CancellationToken cancellationToken)
    {
        await using var scope = ScopeFor(claimed.TenantId);
        var context = scope.ServiceProvider.GetRequiredService<TakeoffDbContext>();
        if (await context.Revisions.FirstOrDefaultAsync(r => r.Id == claimed.Id, cancellationToken) is not { } revision) return; // bu arada silindi
        update(revision);
        await context.SaveChangesAsync(cancellationToken);
    }

    private AsyncServiceScope ScopeFor(Guid tenantId)
    {
        var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Use(tenantId);
        return scope;
    }
}
