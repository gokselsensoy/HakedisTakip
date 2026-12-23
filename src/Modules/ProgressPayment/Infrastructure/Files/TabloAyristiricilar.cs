using BuildingBlocks.Infrastructure.Files;
using FluentValidation;
using FluentValidation.Results;
using Modules.ProgressPayment.Application.Features.Endeksler;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Enums;
using SharedKernel;
using System.Globalization;

namespace Modules.ProgressPayment.Infrastructure.Files
{
    /// <summary>Kullanıcının seçtiği sütun adları; boş bırakılanlar başlık adından bulunur.</summary>
    public record KalemSutunlari(string? PozNo, string? Tanim, string? Birim, string? Miktar, string? BirimFiyat);

    public record KalemOnizlemeSatiri(int SatirNo, string PozNo, string Tanim, string Birim, decimal? Miktar, decimal? BirimFiyat, string? Hata);

    /// <param name="Eslesme">Alan → dosyadaki sütun adı; bulunamayan alan null.</param>
    public record KalemOnizleme(string[] Basliklar, Dictionary<string, string?> Eslesme, List<KalemOnizlemeSatiri> Satirlar, int HataliSatirSayisi);

    /// <summary>Sözleşme birim fiyat cetveli. Hatalı satırlar listeyi düşürmez; ekranda gösterilir ve alınmaz.</summary>
    public static class KalemDosyasi
    {
        private static readonly (string Alan, string[] Adlar)[] Sutunlar =
        [
            ("pozNo", ["pozno", "poz", "pozkodu", "sırano", "iskalemino", "işkalemino"]),
            ("tanim", ["tanım", "tanim", "tanımı", "imalatınadı", "imalatıncinsi", "imalatcinsi", "işkaleminadı", "yapılacakişincinsi", "açıklama", "aciklama"]),
            ("birim", ["birim", "birimi", "ölçübirimi", "ölçüsü"]),
            ("miktar", ["miktar", "miktarı", "miktari", "metraj", "keşifmiktarı", "sözleşmemiktarı"]),
            ("birimFiyat", ["birimfiyat", "birimfiyatı", "birimfiyati", "fiyat", "teklifedilenbirimfiyat", "sözleşmebirimfiyatı"]),
        ];

        public static KalemOnizleme Oku(Stream icerik, string dosyaAdi, KalemSutunlari secim)
        {
            var tablo = TableFile.Read(icerik, dosyaAdi, Sutunlar.SelectMany(s => s.Adlar));
            string?[] secilen = [secim.PozNo, secim.Tanim, secim.Birim, secim.Miktar, secim.BirimFiyat];
            var index = Sutunlar.Select((s, i) => string.IsNullOrWhiteSpace(secilen[i]) ? tablo.Find(s.Adlar) : tablo.Find(secilen[i]!)).ToArray();

            var satirlar = new List<KalemOnizlemeSatiri>();
            var ilkSatir = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in index.Contains(-1) ? [] : tablo.Rows)
            {
                var (poz, tanim, birim) = (r[index[0]], r[index[1]], MeasureUnit.Normalize(r[index[2]]));
                decimal? miktar = TableFile.TryParseNumber(r[index[3]], out var m) ? Math.Round(m, 3, MidpointRounding.AwayFromZero) : null;
                decimal? fiyat = TableFile.TryParseNumber(r[index[4]], out var f) ? Math.Round(f, 2, MidpointRounding.AwayFromZero) : null;
                var hatalar = new List<string>();
                if (poz.Length is 0 or > 50) hatalar.Add("poz no boş veya çok uzun");
                else if (!ilkSatir.TryAdd(poz, r.RowNo)) hatalar.Add($"poz {ilkSatir[poz]}. satırda da var");
                if (tanim.Length is 0 or > 500) hatalar.Add("tanım boş veya çok uzun");
                if (birim.Length is 0 or > 20) hatalar.Add("birim boş veya çok uzun");
                if (miktar is null or <= 0) hatalar.Add($"miktar okunamadı: '{r[index[3]]}'");
                if (fiyat is null or <= 0) hatalar.Add($"birim fiyat okunamadı: '{r[index[4]]}'");
                satirlar.Add(new(r.RowNo, poz, tanim, birim, miktar, fiyat, hatalar.Count == 0 ? null : string.Join("; ", hatalar)));
            }
            return new(tablo.Headers.Where(h => h.Length > 0).Distinct().ToArray(),
                Sutunlar.Select((s, i) => (s.Alan, Baslik: index[i] < 0 ? null : tablo.Headers[index[i]])).ToDictionary(x => x.Alan, x => x.Baslik),
                satirlar, satirlar.Count(s => s.Hata is not null));
        }
    }

    /// <summary>Metraj cetveli: Açıklama, Adet, En, Boy, Yükseklik, Minha. Tek hatalı satırda dosya alınmaz.</summary>
    public static class MetrajDosyasi
    {
        private static readonly string[] Aciklama = ["açıklama", "aciklama", "tanım", "mahal", "imalatınyeri", "yeri"];
        private static readonly string[] Adet = ["adet", "benzeri", "adedi", "sayı"];
        private static readonly string[] En = ["en", "genişlik"];
        private static readonly string[] Boy = ["boy", "uzunluk"];
        private static readonly string[] Yukseklik = ["yükseklik", "yuk", "yük", "h", "derinlik"];
        private static readonly string[] Minha = ["minha", "düşülen", "boşluk"];

        public static List<MetrajGirdisi> Oku(Stream icerik, string dosyaAdi)
        {
            var tablo = TableFile.Read(icerik, dosyaAdi, [.. Aciklama, .. Adet, .. En, .. Boy, .. Yukseklik, .. Minha]);
            var a = tablo.Find(Aciklama);
            if (a < 0) throw TableFile.Invalid("Başlık", "Açıklama sütunu bulunamadı.");
            int[] olcu = [tablo.Find(Adet), tablo.Find(En), tablo.Find(Boy), tablo.Find(Yukseklik)];
            if (olcu.All(i => i < 0)) throw TableFile.Invalid("Başlık", "Adet, En, Boy veya Yükseklik sütunlarından en az biri olmalıdır.");
            var minha = tablo.Find(Minha);

            var kaynak = Path.GetFileName(dosyaAdi) is { Length: > 150 } uzun ? uzun[..150] : Path.GetFileName(dosyaAdi);
            var sonuc = new List<MetrajGirdisi>();
            var hatalar = new List<ValidationFailure>();
            foreach (var r in tablo.Rows)
            {
                var d = new decimal?[4];
                for (var i = 0; i < 4; i++)
                {
                    if (r[olcu[i]].Length == 0) continue;
                    if (TableFile.TryParseNumber(r[olcu[i]], out var v) && v > 0) d[i] = v;
                    else hatalar.Add(new($"Satır {r.RowNo}", $"Satır {r.RowNo}: '{r[olcu[i]]}' geçerli bir ölçü değil."));
                }
                if (r[a].Length == 0) hatalar.Add(new($"Satır {r.RowNo}", $"Satır {r.RowNo}: açıklama boş."));
                sonuc.Add(new(r[a], d[0] ?? 1, d[1], d[2], d[3],
                    r[minha].ToLowerInvariant() is "e" or "evet" or "x" or "1" or "minha" or "-", MetrajKaynagi.Excel, $"{kaynak} · satır {r.RowNo}"));
                if (hatalar.Count >= 50) break;
            }
            if (hatalar.Count > 0) throw new ValidationException(hatalar);
            return sonuc.Count > 0 ? sonuc : throw TableFile.Invalid("Dosya", "Başlık satırının altında metraj satırı yok.");
        }
    }

    /// <summary>Endeks değerleri: Endeks Kodu, Ay (2026-01, 01.2026 veya tarih), Değer.</summary>
    public static class EndeksDosyasi
    {
        private static readonly string[] Kod = ["endekskodu", "endeks", "kod", "kodu"];
        private static readonly string[] Ay = ["ay", "dönem", "tarih"];
        private static readonly string[] Deger = ["değer", "deger", "endeksdeğeri", "fiyat"];
        private static readonly string[] AyBicimleri = ["yyyy-MM", "yyyy-M", "MM.yyyy", "M.yyyy", "MM/yyyy", "yyyy-MM-dd", "dd.MM.yyyy"];

        public static List<EndeksSatiri> Oku(Stream icerik, string dosyaAdi)
        {
            var tablo = TableFile.Read(icerik, dosyaAdi, [.. Kod, .. Ay, .. Deger]);
            int k = tablo.Find(Kod), a = tablo.Find(Ay), d = tablo.Find(Deger);
            if (k < 0 || a < 0 || d < 0) throw TableFile.Invalid("Başlık", "Endeks Kodu, Ay ve Değer sütunları gereklidir.");
            var sonuc = new List<EndeksSatiri>();
            var hatalar = new List<ValidationFailure>();
            foreach (var r in tablo.Rows)
            {
                if (r[k].Length > 0
                    && DateOnly.TryParseExact(r[a], AyBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ay)
                    && TableFile.TryParseNumber(r[d], out var deger) && deger > 0)
                    sonuc.Add(new(r[k], ay, deger));
                else
                    hatalar.Add(new($"Satır {r.RowNo}", $"Satır {r.RowNo}: kod, ay veya değer okunamadı."));
                if (hatalar.Count >= 50) break;
            }
            return hatalar.Count > 0 ? throw new ValidationException(hatalar) : sonuc;
        }
    }
}
