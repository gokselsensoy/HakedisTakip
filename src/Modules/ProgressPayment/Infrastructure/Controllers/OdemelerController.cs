using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.ProgressPayment.Application.Features.Kapanis;
using Modules.ProgressPayment.Application.Features.Odemeler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Domain.ValueObjects;

namespace Modules.ProgressPayment.Infrastructure.Controllers
{
    /// <summary>Onaylı hakedişlerin ödeme takibi, e-fatura taslağı ve firma çapında ödeme raporu.</summary>
    [ApiController]
    [Route("api")]
    public class OdemelerController(ISender sender) : ControllerBase
    {
        [HttpGet("odemeler")]
        public Task<OdemeRaporuDto> Rapor(CancellationToken ct) => sender.Send(new GetOdemeRaporuQuery(), ct);

        [HttpGet("hakedisler/{id:guid}/odeme")]
        public Task<OdemeDosyasiDto> Dosya(Guid id, CancellationToken ct) => sender.Send(new GetOdemeDosyasiQuery(id), ct);

        [Authorize(Policy = Permissions.RecordPayments)]
        [HttpPut("hakedisler/{id:guid}/odeme/belgeler")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Belgeler(Guid id, [FromBody] BelgelerIstegi istek, CancellationToken ct)
        {
            await sender.Send(new KaydetOdemeBelgeleriCommand(id, istek.FaturaNo, istek.FaturaTarihi, istek.TahakkukTarihi, istek.Belgeler ?? []), ct);
            return NoContent();
        }

        /// <summary>Yapılmış bir ödemeyi kaydeder; para göndermez. Aranan belge eksikse reddedilir.</summary>
        [Authorize(Policy = Permissions.RecordPayments)]
        [HttpPost("hakedisler/{id:guid}/odeme/kayitlar")]
        public Task<Guid> Ekle(Guid id, [FromBody] OdemeIstegi istek, CancellationToken ct) =>
            sender.Send(new EkleOdemeCommand(id, istek.Tarih, istek.Tutar, istek.Aciklama), ct);

        [Authorize(Policy = Permissions.RecordPayments)]
        [HttpDelete("hakedisler/{id:guid}/odeme/kayitlar/{odemeId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Sil(Guid id, Guid odemeId, CancellationToken ct)
        {
            await sender.Send(new SilOdemeCommand(id, odemeId), ct);
            return NoContent();
        }

        /// <summary>Taşeronun keseceği faturanın UBL-TR taslağı (imzasız, gönderilmez).</summary>
        [HttpGet("hakedisler/{id:guid}/e-fatura")]
        [Produces("application/xml", "application/json")]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> EFatura(Guid id, CancellationToken ct)
        {
            var dosya = await sender.Send(new GetEFaturaTaslagiQuery(id), ct);
            return File(dosya.Icerik, dosya.IcerikTuru, dosya.DosyaAdi);
        }

        public record BelgelerIstegi(string? FaturaNo, DateOnly? FaturaTarihi, DateOnly? TahakkukTarihi, List<OdemeBelgeGirdisi>? Belgeler);
        public record OdemeIstegi(DateOnly Tarih, decimal Tutar, string? Aciklama);
    }

    /// <summary>Sözleşmenin kapanışı: kabul tarihleri, ödeme koşulları ve teminat iadesi.</summary>
    [ApiController]
    [Route("api/sozlesmeler/{id:guid}")]
    public class KapanisController(ISender sender) : ControllerBase
    {
        [HttpGet("kapanis")]
        public Task<KapanisDto> Kapanis(Guid id, CancellationToken ct) => sender.Send(new GetKapanisQuery(id), ct);

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPut("odeme-kosullari")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> OdemeKosullari(Guid id, [FromBody] OdemeKosullariDto kosullar, CancellationToken ct)
        {
            await sender.Send(new BelirleOdemeKosullariCommand(id, kosullar), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPut("kabul-tarihleri")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> KabulTarihleri(Guid id, [FromBody] KabulTarihleri tarihler, CancellationToken ct)
        {
            await sender.Send(new BelirleKabulTarihleriCommand(id, tarihler), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.RecordPayments)]
        [HttpPost("teminat-iadeleri")]
        public Task<Guid> IadeEkle(Guid id, [FromBody] TeminatIadesiIstegi istek, CancellationToken ct) =>
            sender.Send(new EkleTeminatIadesiCommand(id, istek.Tur, istek.Tutar, istek.Tarih, istek.Aciklama), ct);

        [Authorize(Policy = Permissions.RecordPayments)]
        [HttpDelete("teminat-iadeleri/{iadeId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> IadeSil(Guid id, Guid iadeId, CancellationToken ct)
        {
            await sender.Send(new SilTeminatIadesiCommand(id, iadeId), ct);
            return NoContent();
        }

        public record TeminatIadesiIstegi(TeminatTuru Tur, decimal Tutar, DateOnly Tarih, string? Aciklama);
    }
}
