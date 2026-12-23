namespace Modules.Catalog.Contracts;

public record CatalogPrice(string PozCode, string Description, string Unit, decimal UnitPrice, string BookName, DateOnly ValidFrom);

/// <summary>Birim fiyat kataloğuna diğer modüllerin erişim yolu. Yalnız geçerli firmanın listelerini görür.</summary>
public interface ICatalogPrices
{
    /// <summary>Verilen tarihte geçerli fiyatlar. Listede bulunmayan poz sonuçta yer almaz.</summary>
    Task<IReadOnlyDictionary<string, CatalogPrice>> FindAsync(IReadOnlyCollection<string> pozCodes, DateOnly date, CancellationToken cancellationToken = default);
}

/// <summary>Modelden metraj çıkarılırken uygulanan ölçü kuralları.</summary>
/// <param name="IsVerified">Kurallar resmi metinle karşılaştırılıp firma tarafından doğrulandı mı?</param>
/// <param name="WallOpeningThreshold">Duvar yüzeyinde bu alana (m²) kadar olan boşluk düşülmez. 0: bütün boşluklar düşülür.</param>
/// <param name="DeductFormworkContact">Betonarme elemanların birbirine değen yüzleri kalıp alanından düşülür.</param>
/// <param name="DeviationTolerancePercent">Modeldeki miktar ile geometriden hesaplanan arasında uyarı verilmeyen fark (%).</param>
/// <param name="Rebar">Betonun metreküpüne düşen donatı (kg/m³).</param>
public record MeasurementRules(
    string Name, string? Source, bool IsVerified, decimal WallOpeningThreshold, bool DeductFormworkContact,
    decimal DeviationTolerancePercent, RebarRatios Rebar);

public record RebarRatios(decimal Footing, decimal Column, decimal Beam, decimal Slab, decimal Wall, decimal Other);

public interface IMeasurementRules
{
    Task<MeasurementRules> GetAsync(CancellationToken cancellationToken = default);
}
