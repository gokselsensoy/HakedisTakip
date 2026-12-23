using BuildingBlocks.Application.Common;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;
using Modules.Tender.Checks;
using Modules.Tender.Reading;

namespace Modules.Tender.Domain;

/// <summary>Teklif hazırlanan bir ihale ve ona ait belgeler.</summary>
public class TenderFile : TenantAggregateRoot
{
    public const int NameMaxLength = 300;
    public const int RegistrationNoMaxLength = 30;

    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = null!;
    /// <summary>İhale kayıt numarası (İKN).</summary>
    public string? RegistrationNo { get; private set; }
    /// <summary>Pozların karşılaştırılacağı birim fiyat listesinin tarihi.</summary>
    public DateOnly PriceDate { get; private set; }
    public IReadOnlyList<NonPriceBand> Bands { get; private set; } = [];
    public Guid? ContractId { get; private set; }
    public DateTime? SentToContractAt { get; private set; }

    private TenderFile() { }

    public static TenderFile Create(Guid projectId, string name, string? registrationNo, DateOnly priceDate)
    {
        var tender = new TenderFile { Id = Guid.NewGuid(), ProjectId = projectId };
        tender.Update(name, registrationNo, priceDate, []);
        return tender;
    }

    public void Update(string name, string? registrationNo, DateOnly priceDate, IReadOnlyList<NonPriceBand> bands)
    {
        EnsureOpen();
        (Name, RegistrationNo, PriceDate, Bands) = (name.Trim(), string.IsNullOrWhiteSpace(registrationNo) ? null : registrationNo.Trim(), priceDate, bands);
    }

    public void SendToContract(Guid contractId, DateTime now)
    {
        EnsureOpen();
        (ContractId, SentToContractAt) = (contractId, now);
    }

    public void EnsureOpen()
    {
        if (ContractId is not null)
            throw new DomainException("Bu teklif sözleşmeye aktarıldı; artık değiştirilemez.", ErrorCodes.DomainRuleViolation);
    }
}

/// <summary>Yüklenen belge ve okunan içeriği. İçerik yükleme sırasında bir kez okunur, sonradan değişmez.</summary>
public class TenderDocument : TenantAggregateRoot
{
    public const int FileNameMaxLength = 255;

    public Guid TenderId { get; private set; }
    /// <summary>true: firmanın fiyatladığı teklif; false: idarenin ihale belgesi.</summary>
    public bool IsOffer { get; private set; }
    public string FileName { get; private set; } = null!;
    public string StorageKey { get; private set; } = null!;
    public long Size { get; private set; }
    public string Sha256 { get; private set; } = null!;
    public int PageCount { get; private set; }
    public int ItemCount { get; private set; }
    public DocumentContent Content { get; private set; } = null!;

    private TenderDocument() { }

    public static TenderDocument Create(Guid tenderId, bool isOffer, string fileName, string storageKey, long size, string sha256, DocumentContent content) => new()
    {
        Id = Guid.NewGuid(), TenderId = tenderId, IsOffer = isOffer, FileName = fileName, StorageKey = storageKey, Size = size, Sha256 = sha256,
        PageCount = content.Pages.Count, ItemCount = content.Items.Count, Content = content
    };
}
