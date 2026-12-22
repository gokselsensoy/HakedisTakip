using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;

namespace Modules.ProgressPayment.Application.Abstractions.Services
{
    /// <summary>
    /// Hakediş raporunu belirli bir dosya formatında üretir. Her format (Excel, PDF) ayrı bir
    /// implementasyondur; yeni format eklemek için sadece yeni bir sınıf yazıp DI'a kaydetmek yeterlidir.
    /// </summary>
    public interface IHakedisRaporuOlusturucu
    {
        RaporFormati Format { get; }

        RaporDosyasi Olustur(HakedisRaporVerisiDto veri);
    }
}
