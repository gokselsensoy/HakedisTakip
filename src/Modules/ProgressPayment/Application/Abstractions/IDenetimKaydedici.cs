namespace Modules.ProgressPayment.Application.Abstractions
{
    /// <summary>
    /// Yalnız eklenen, hash zincirli denetim kaydı. Komutla aynı veritabanı işleminde yazılır: komut geri alınırsa
    /// kaydı da olmaz, kaydı yazılamayan komut da gerçekleşmez.
    /// </summary>
    public interface IDenetimKaydedici
    {
        Task KaydetAsync(object komut, object? sonuc, CancellationToken cancellationToken = default);
    }
}
