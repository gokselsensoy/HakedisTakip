using System.Globalization;
using System.Xml.Linq;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using BuildingBlocks.Application.Exceptions;
using Modules.Identity.Contracts;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Hakedisler.DTOs;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Application.Services;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Repositories;

namespace Modules.ProgressPayment.Application.Features.Odemeler;

/// <summary>
/// Taşeronun ana yükleniciye keseceği faturanın UBL-TR 1.2 taslağı. Yalnız örnek/kontrol amaçlıdır: imzasızdır,
/// GİB'e veya bir entegratöre gönderilmez.
/// </summary>
public record GetEFaturaTaslagiQuery(Guid HakedisId) : IRequest<RaporDosyasi>;

public class GetEFaturaTaslagiQueryHandler(
    IHakedisRepository hakedisler, ISozlesmeRepository sozlesmeler, ITaseronRepository taseronlar,
    IOdemeTakibiRepository takipler, ICompanyDirectory firma) : IRequestHandler<GetEFaturaTaslagiQuery, RaporDosyasi>
{
    public async Task<RaporDosyasi> Handle(GetEFaturaTaslagiQuery request, CancellationToken cancellationToken)
    {
        var hakedis = await hakedisler.OnayliBulAsync(request.HakedisId, cancellationToken);
        var sozlesme = await sozlesmeler.BulAsync(hakedis.SozlesmeId, cancellationToken);
        var taseron = await taseronlar.GetByIdAsync(sozlesme.TaseronId, cancellationToken) ?? throw new NotFoundException("Taseron", sozlesme.TaseronId);
        var alici = await firma.FindCurrentAsync(cancellationToken) ?? throw new NotFoundException("Company", hakedis.TenantId);
        var takip = await takipler.GetByHakedisAsync(hakedis.Id, cancellationToken);

        var simdi = TurkiyeSaati.Simdi;
        var icmal = hakedis.Icmal;
        var fatura = new FaturaGirdisi(
            Satici: new("Taşeron", taseron.Unvan, taseron.VergiNo, taseron.VergiDairesi, taseron.Adres, taseron.Ilce, taseron.Il),
            Alici: new("Firma", alici.Name, alici.TaxNumber, alici.TaxOffice, alici.Address, alici.District, alici.City),
            Ettn: hakedis.Id,
            SiraNo: hakedis.DonemNo,
            Zaman: takip?.FaturaTarihi is { } t ? t.ToDateTime(TimeOnly.MinValue) : simdi,
            Aciklama: $"{sozlesme.SozlesmeNo} sözleşmesi, {hakedis.DonemNo} no'lu {(hakedis.Kesin ? "kesin hakediş" : "hakediş")} bedeli " +
                      $"({hakedis.DonemBaslangic:dd.MM.yyyy} - {hakedis.DonemBitis:dd.MM.yyyy})",
            Matrah: icmal.BuDonemIsTutari + icmal.FiyatFarkiTutari,
            KdvOrani: hakedis.HesapProfili.KdvOrani,
            Kdv: icmal.KdvTutari,
            TevkifatKodu: icmal.TevkifatUygulandi ? hakedis.HesapProfili.TevkifatKodu : null,
            TevkifatOrani: hakedis.HesapProfili.KdvTevkifatOrani,
            Tevkifat: icmal.TevkifEdilenKdv);

        if (UblFaturaTaslagi.Eksikler(fatura) is { Count: > 0 } eksikler)
            throw new ValidationException(eksikler.Select(e => new ValidationFailure("EFatura", e)));

        using var bellek = new MemoryStream();
        await UblFaturaTaslagi.Olustur(fatura).SaveAsync(bellek, SaveOptions.None, cancellationToken);
        var no = string.Concat(sozlesme.SozlesmeNo.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '-'));
        return new(bellek.ToArray(), "application/xml", $"EFatura_Taslak_{no}_No{hakedis.DonemNo:00}.xml");
    }
}

public record FaturaTarafi(string Etiket, string Unvan, string? VergiNo, string? VergiDairesi, string? Adres, string? Ilce, string? Il);

/// <param name="TevkifatKodu">Tevkifat uygulanmıyorsa null; fatura SATIS türünde olur.</param>
public record FaturaGirdisi(
    FaturaTarafi Satici, FaturaTarafi Alici, Guid Ettn, int SiraNo, DateTime Zaman, string Aciklama,
    decimal Matrah, decimal KdvOrani, decimal Kdv, string? TevkifatKodu, decimal TevkifatOrani, decimal Tevkifat);

/// <summary>
/// UBL 2.1 fatura XML'i (GİB UBL-TR 1.2 Fatura ve Kod Listeleri kılavuzlarına göre). Saf fonksiyon. Eleman sırası şemanın parçasıdır.
/// Stopaj, damga vergisi, teminat ve diğer kesintiler fatura kalemi değildir; faturada yer almaz.
/// </summary>
public static class UblFaturaTaslagi
{
    private static readonly XNamespace Inv = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    public static IReadOnlyList<string> Eksikler(FaturaGirdisi f)
    {
        var eksik = new List<string>();
        foreach (var t in new[] { f.Satici, f.Alici })
        {
            void Zorunlu(string? deger, string ad) { if (string.IsNullOrWhiteSpace(deger)) eksik.Add($"{t.Etiket} bilgisi eksik: {ad}."); }
            Zorunlu(t.VergiNo, "vergi no");
            if (t.VergiNo?.Length != 11) Zorunlu(t.VergiDairesi, "vergi dairesi"); // şahısta (TCKN) aranmaz
            Zorunlu(t.Ilce, "ilçe");
            Zorunlu(t.Il, "il");
        }
        if (f.Matrah <= 0) eksik.Add("Tutarı sıfır veya eksi olan hakediş için fatura kesilmez.");
        return eksik;
    }

    public static XDocument Olustur(FaturaGirdisi f) => new(new XDeclaration("1.0", "utf-8", null),
        new XElement(Inv + "Invoice",
            new XAttribute("xmlns", Inv), new XAttribute(XNamespace.Xmlns + "cac", Cac), new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            B("UBLVersionID", "2.1"),
            B("CustomizationID", "TR1.2"),
            B("ProfileID", "TEMELFATURA"),
            B("ID", $"TSL{f.Zaman.Year:0000}{f.SiraNo:000000000}"),
            B("CopyIndicator", "false"),
            B("UUID", f.Ettn.ToString()),
            B("IssueDate", f.Zaman.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            B("IssueTime", f.Zaman.ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
            B("InvoiceTypeCode", f.TevkifatKodu is null ? "SATIS" : "TEVKIFAT"),
            B("Note", "TASLAK - İmzasızdır, mali değeri yoktur. HakedisTakip tarafından örnek olarak üretilmiştir."),
            B("DocumentCurrencyCode", "TRY"),
            B("LineCountNumeric", "1"),
            A("AccountingSupplierParty", Taraf(f.Satici)),
            A("AccountingCustomerParty", Taraf(f.Alici)),
            VergiToplami(f),
            f.TevkifatKodu is null ? null : A("WithholdingTaxTotal",
                Para("TaxAmount", f.Tevkifat),
                A("TaxSubtotal",
                    Para("TaxableAmount", f.Kdv),
                    Para("TaxAmount", f.Tevkifat),
                    B("Percent", Oran(f.TevkifatOrani)),
                    A("TaxCategory", A("TaxScheme", B("Name", "KDV Tevkifatı"), B("TaxTypeCode", f.TevkifatKodu))))),
            A("LegalMonetaryTotal",
                Para("LineExtensionAmount", f.Matrah),
                Para("TaxExclusiveAmount", f.Matrah),
                Para("TaxInclusiveAmount", f.Matrah + f.Kdv),
                Para("PayableAmount", f.Matrah + f.Kdv - f.Tevkifat)),
            A("InvoiceLine",
                B("ID", "1"),
                new XElement(Cbc + "InvoicedQuantity", new XAttribute("unitCode", "C62"), "1"),
                Para("LineExtensionAmount", f.Matrah),
                VergiToplami(f),
                A("Item", B("Name", f.Aciklama)),
                A("Price", Para("PriceAmount", f.Matrah)))));

    private static XElement VergiToplami(FaturaGirdisi f) => A("TaxTotal",
        Para("TaxAmount", f.Kdv),
        A("TaxSubtotal",
            Para("TaxableAmount", f.Matrah),
            Para("TaxAmount", f.Kdv),
            B("Percent", Oran(f.KdvOrani)),
            A("TaxCategory", A("TaxScheme", B("Name", "Katma Değer Vergisi"), B("TaxTypeCode", "0015")))));

    private static XElement Taraf(FaturaTarafi t)
    {
        var sahis = t.VergiNo!.Length == 11;
        return A("Party",
            A("PartyIdentification", new XElement(Cbc + "ID", new XAttribute("schemeID", sahis ? "TCKN" : "VKN"), t.VergiNo)),
            sahis ? null : A("PartyName", B("Name", t.Unvan)),
            A("PostalAddress",
                string.IsNullOrWhiteSpace(t.Adres) ? null : B("StreetName", t.Adres),
                B("CitySubdivisionName", t.Ilce!),
                B("CityName", t.Il!),
                A("Country", B("Name", "Türkiye"))),
            string.IsNullOrWhiteSpace(t.VergiDairesi) ? null : A("PartyTaxScheme", A("TaxScheme", B("Name", t.VergiDairesi))),
            sahis ? Sahis(t.Unvan) : null);
    }

    /// <summary>Şahıs firmasında ad ve soyad ayrı yazılır; soyadın son kelime olduğu varsayılır.</summary>
    private static XElement Sahis(string unvan)
    {
        var ad = unvan.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return A("Person", B("FirstName", ad.Length > 1 ? string.Join(' ', ad[..^1]) : unvan), B("FamilyName", ad[^1]));
    }

    private static XElement A(string ad, params object?[] icerik) => new(Cac + ad, icerik);
    private static XElement B(string ad, string deger) => new(Cbc + ad, deger);
    private static XElement Para(string ad, decimal tutar) =>
        new(Cbc + ad, new XAttribute("currencyID", "TRY"), tutar.ToString("0.00", CultureInfo.InvariantCulture));
    private static string Oran(decimal oran) => (oran * 100).ToString("0.##", CultureInfo.InvariantCulture);
}
