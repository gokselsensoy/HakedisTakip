using BuildingBlocks.Application.Messaging;
using System.Text.Json;

namespace BuildingBlocks.Infrastructure.Outbox
{
    public class OutboxMessage
    {
        public const int MaxAttempts = 10;

        public Guid Id { get; private set; }
        public Guid TenantId { get; private set; }
        public string Type { get; private set; } = null!;
        public string Payload { get; private set; } = null!;
        public DateTime OccurredAt { get; private set; }
        public DateTime? ProcessedAt { get; private set; }
        public DateTime? NextAttemptAt { get; private set; }
        public int Attempts { get; private set; }
        public string? LastError { get; private set; }

        private OutboxMessage() { }

        public static OutboxMessage From(IIntegrationEvent e, Guid tenantId) => new()
        {
            Id = e.EventId,
            TenantId = tenantId,
            Type = e.GetType().FullName!,
            Payload = JsonSerializer.Serialize(e, e.GetType()),
            OccurredAt = DateTime.UtcNow
        };

        public void MarkProcessed()
        {
            Attempts++;
            ProcessedAt = DateTime.UtcNow;
            LastError = null;
        }

        public void MarkFailed(string error)
        {
            Attempts++;
            LastError = error.Length > 2000 ? error[..2000] : error;
            NextAttemptAt = DateTime.UtcNow.AddSeconds(Math.Pow(2, Attempts) * 5);
        }
    }
}
