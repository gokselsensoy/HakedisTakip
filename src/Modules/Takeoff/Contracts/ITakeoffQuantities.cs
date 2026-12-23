namespace Modules.Takeoff.Contracts;

/// <summary>IFC modelinden çıkan poz miktarlarına diğer modüllerin erişim yolu. Yalnız geçerli firmanın modellerini görür.</summary>
public interface ITakeoffQuantities
{
    /// <summary>Revizyonların metrajını güncel eşleme kurallarıyla hesaplar. Projede bulunmayan veya okunmamış revizyon hata verir.</summary>
    Task<IReadOnlyList<ModelQuantities>> GetAsync(
        Guid projectId, IReadOnlyCollection<Guid> revisionIds, DateOnly priceDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tasarım programında açık olan modelin elemanlarını aynı kurallarla hesaplar; hiçbir şey kaydedilmez.
    /// Geometri hesabı yapılmaz, bu yüzden kalıp alanı çıkmaz.
    /// </summary>
    Task<LiveQuantities> MeasureAsync(
        string model, IReadOnlyCollection<LiveElement> elements, DateOnly priceDate, CancellationToken cancellationToken = default);
}

/// <summary>Tasarım programından gelen eleman. Miktarlar IFC adlarıyla (NetVolume, NetSideArea…), metre, m² ve m³ olarak verilir.</summary>
public record LiveElement(
    string GlobalId, string IfcClass, string? PredefinedType, string? Name, string? TypeName, string? Storey, decimal? StoreyElevation,
    IReadOnlyList<string>? Materials, string? ClassificationCode, IReadOnlyDictionary<string, decimal>? Quantities);

public record LiveQuantities(ModelQuantities Totals, IReadOnlyList<LiveElementTakeoff> Elements);

/// <param name="PozCodes">Elemanın bağlandığı pozlar; miktarı hesaplanamayanlar da vardır.</param>
/// <param name="IsUnmapped">Hiçbir kurala uymadı. Bilerek metraj dışı bırakılan tipte false.</param>
public record LiveElementTakeoff(string GlobalId, IReadOnlyList<string> PozCodes, bool IsUnmapped, IReadOnlyList<string> Issues);

/// <param name="UnmappedCount">Hiçbir poza bağlanmamış, bu yüzden miktarlara girmeyen eleman sayısı.</param>
/// <param name="WarningCount">Miktarında uyarı olan eleman sayısı.</param>
/// <param name="IncompletePozCodes">En az bir elemanın miktarı alınamadığı için toplamı eksik olan pozlar.</param>
public record ModelQuantities(
    Guid RevisionId, Guid ModelId, string Model, string Revision, int ElementCount, int UnmappedCount, int WarningCount, bool HasGeometry,
    IReadOnlyList<PozQuantity> Quantities, IReadOnlyList<string> IncompletePozCodes);

public record PozQuantity(string PozCode, string? Description, string Unit, decimal Quantity, decimal? UnitPrice);
