namespace Modules.Takeoff.Contracts;

/// <summary>IFC modelinden çıkan poz miktarlarına diğer modüllerin erişim yolu. Yalnız geçerli firmanın modellerini görür.</summary>
public interface ITakeoffQuantities
{
    /// <summary>Revizyonların metrajını güncel eşleme kurallarıyla hesaplar. Projede bulunmayan veya okunmamış revizyon hata verir.</summary>
    Task<IReadOnlyList<ModelQuantities>> GetAsync(
        Guid projectId, IReadOnlyCollection<Guid> revisionIds, DateOnly priceDate, CancellationToken cancellationToken = default);
}

/// <param name="UnmappedCount">Hiçbir poza bağlanmamış, bu yüzden miktarlara girmeyen eleman sayısı.</param>
/// <param name="WarningCount">Miktarında uyarı olan eleman sayısı.</param>
public record ModelQuantities(
    Guid RevisionId, Guid ModelId, string Model, string Revision, int ElementCount, int UnmappedCount, int WarningCount, bool HasGeometry,
    IReadOnlyList<PozQuantity> Quantities);

public record PozQuantity(string PozCode, string? Description, string Unit, decimal Quantity, decimal? UnitPrice);
