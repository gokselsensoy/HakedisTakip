using BuildingBlocks.Application.Common;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.Takeoff.Domain;

public enum RevisionStatus { Queued, Reading, Ready, Failed }

/// <summary>Geometri servisinin (aec-worker) sonucu. Servis çalışmasa da metraj modeldeki miktarlardan çıkarılır.</summary>
public enum GeometryStatus { NotRun, Done, NotConfigured, Failed }

/// <summary>Modelin yüklenen bir sürümü. Okuma arka planda yapılır.</summary>
public class ModelRevision : TenantAggregateRoot
{
    public const int LabelMaxLength = 50;
    public const int FileNameMaxLength = 255;
    public const int ErrorMaxLength = 1000;

    public Guid ModelId { get; private set; }
    public int Number { get; private set; }
    public string Label { get; private set; } = null!;
    public string FileName { get; private set; } = null!;
    public string StorageKey { get; private set; } = null!;
    public long Size { get; private set; }
    public string Sha256 { get; private set; } = null!;

    public RevisionStatus Status { get; private set; }
    public string? Error { get; private set; }
    /// <summary>Okuma denemesi. Program okurken kapanırsa süresi dolan iş yeniden alınır.</summary>
    public int Attempts { get; private set; }
    public DateTime? ReadingStartedAt { get; private set; }

    public string? IfcSchema { get; private set; }
    public int ElementCount { get; private set; }
    public GeometryStatus GeometryStatus { get; private set; }
    public string? GeometryError { get; private set; }
    public ReadinessReport? Readiness { get; private set; }

    public RevisionApproval? Approval { get; private set; }

    private ModelRevision() { }

    public static ModelRevision Create(Guid modelId, int number, string label, string fileName, string storageKey, long size, string sha256) => new()
    {
        Id = Guid.NewGuid(), ModelId = modelId, Number = number, Label = label.Trim(), FileName = fileName,
        StorageKey = storageKey, Size = size, Sha256 = sha256
    };

    public void Complete(string schema, int elementCount, GeometryStatus geometry, string? geometryError, ReadinessReport? readiness)
    {
        (Status, Error) = (RevisionStatus.Ready, null);
        (IfcSchema, ElementCount, GeometryStatus, Readiness) = (schema, elementCount, geometry, readiness);
        GeometryError = Truncate(geometryError);
    }

    public void Fail(string error) => (Status, Error) = (RevisionStatus.Failed, Truncate(error));

    /// <summary>Yeniden sıraya alır (ör. geometri servisi sonradan açıldığında).</summary>
    public void Requeue()
    {
        EnsureNotApproved();
        (Status, Error, Attempts, ReadingStartedAt) = (RevisionStatus.Queued, null, 0, null);
    }

    public void Approve(RevisionApproval approval)
    {
        EnsureReady();
        EnsureNotApproved();
        Approval = approval;
    }

    public void EnsureReady()
    {
        if (Status != RevisionStatus.Ready)
            throw new DomainException($"{Label} revizyonu henüz okunmadı.", ErrorCodes.DomainRuleViolation);
    }

    public void EnsureNotApproved()
    {
        if (Approval is not null)
            throw new DomainException($"{Label} revizyonunun metrajı onaylanmış; değiştirilemez.", ErrorCodes.DomainRuleViolation);
    }

    private static string? Truncate(string? text) => text?.Length > ErrorMaxLength ? text[..ErrorMaxLength] : text;
}

/// <summary>Modelin metraja uygunluğu: IDS kuralları ve 0-100 arası skor.</summary>
public record ReadinessReport(int? Score, IReadOnlyList<ReadinessCheck> Checks);

/// <param name="Failed">Kuralı sağlamayan elemanların GlobalId'leri (uzun listede ilk 200).</param>
public record ReadinessCheck(string Name, string Description, int Applicable, int Passed, IReadOnlyList<string> Failed);

/// <summary>
/// Onay anındaki metrajın kopyası. Eşleme kuralları veya fiyatlar sonradan değişse de onaylanan metraj değişmez.
/// </summary>
public record RevisionApproval(
    Guid ContractId, Guid? BaseRevisionId, DateOnly PriceDate, DateTime ApprovedAt, Guid? ApprovedBy, IReadOnlyList<ApprovedLine> Lines);

public record ApprovedLine(string PozCode, string Unit, string GlobalId, string Element, string? Storey, decimal Quantity);
