using BuildingBlocks.Domain.SeedWork;

namespace Modules.Catalog.Domain;

/// <summary>
/// Belirli bir tarihten itibaren geçerli birim fiyat listesi (ör. "ÇŞB 2026 Temmuz"). Listeler değiştirilmez;
/// fiyat güncellemesi yeni tarihli bir listedir, böylece geçmiş bir tarihin fiyatı her zaman bulunabilir.
/// </summary>
public class UnitPriceBook : TenantAggregateRoot
{
    public const int NameMaxLength = 200;

    public string Name { get; private set; } = null!;
    public DateOnly ValidFrom { get; private set; }

    private readonly List<UnitPriceItem> _items = [];
    public IReadOnlyCollection<UnitPriceItem> Items => _items.AsReadOnly();

    private UnitPriceBook() { }

    public static UnitPriceBook Create(string name, DateOnly validFrom, IEnumerable<PriceRow> rows)
    {
        var book = new UnitPriceBook { Id = Guid.NewGuid(), Name = name.Trim(), ValidFrom = validFrom };
        book._items.AddRange(rows.Select(r => new UnitPriceItem(book.Id, r)));
        return book;
    }
}

public record PriceRow(string PozCode, string Description, string Unit, decimal UnitPrice);

public class UnitPriceItem : Entity
{
    public const int DescriptionMaxLength = 500;
    public const int UnitMaxLength = 20;

    public Guid BookId { get; private set; }
    public string PozCode { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string Unit { get; private set; } = null!;
    public decimal UnitPrice { get; private set; }

    private UnitPriceItem() { }

    internal UnitPriceItem(Guid bookId, PriceRow row)
    {
        Id = Guid.NewGuid();
        BookId = bookId;
        (PozCode, Description, Unit, UnitPrice) = row;
    }
}
