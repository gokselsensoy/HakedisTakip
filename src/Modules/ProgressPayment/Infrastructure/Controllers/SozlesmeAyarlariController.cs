using BuildingBlocks.Application.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.ProgressPayment.Application.Features.IsDegisiklikleri;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands;
using Modules.ProgressPayment.Application.Features.Sozlesmeler.DTOs;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Infrastructure.Files;

namespace Modules.ProgressPayment.Infrastructure.Controllers
{
    /// <summary>Sözleşmenin fiyat farkı hükümleri, iş programı, onay aşamaları, dosyadan kalemleri ve iş değişiklikleri.</summary>
    [ApiController]
    [Route("api/sozlesmeler/{id:guid}")]
    public class SozlesmeAyarlariController(ISender sender) : ControllerBase
    {
        private const long EnBuyukDosya = 10 * 1024 * 1024;

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPut("fiyat-farki")]
        public async Task<IActionResult> FiyatFarki(Guid id, [FromBody] FiyatFarkiAyariDto ayar, CancellationToken ct)
        {
            await sender.Send(new BelirleFiyatFarkiCommand(id, ayar), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpDelete("fiyat-farki")]
        public async Task<IActionResult> FiyatFarkiKaldir(Guid id, CancellationToken ct)
        {
            await sender.Send(new BelirleFiyatFarkiCommand(id, null), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPut("is-programi")]
        public async Task<IActionResult> IsProgrami(Guid id, [FromBody] List<IsProgramiAyiDto> aylar, CancellationToken ct)
        {
            await sender.Send(new BelirleIsProgramiCommand(id, aylar), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPut("onay-asamalari")]
        public async Task<IActionResult> OnayAsamalari(Guid id, [FromBody] List<OnayAsamasi> asamalar, CancellationToken ct)
        {
            await sender.Send(new BelirleOnayAsamalariCommand(id, asamalar), ct);
            return NoContent();
        }

        /// <summary>Birim fiyat cetveli dosyasını okur, sütunları eşleştirir ve satır hatalarını gösterir; hiçbir şey kaydetmez.</summary>
        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPost("kalem-dosyasi")]
        [RequestSizeLimit(EnBuyukDosya)]
        public async Task<KalemOnizleme> KalemDosyasiOnizle(IFormFile file, [FromForm] KalemSutunlari sutunlar, CancellationToken ct) =>
            KalemDosyasi.Oku(await file.BellegeAl(ct), file.FileName, sutunlar);

        /// <summary>Önizlemede onaylanan kalemleri tek işlemde ekler.</summary>
        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPost("kalemler/toplu")]
        public Task<int> KalemleriEkle(Guid id, [FromBody] List<YeniKalemDto> kalemler, CancellationToken ct) =>
            sender.Send(new EkleSozlesmeKalemleriCommand(id, kalemler), ct);

        [HttpGet("is-degisiklikleri")]
        public Task<List<IsDegisikligiDto>> IsDegisiklikleri(Guid id, CancellationToken ct) => sender.Send(new GetIsDegisiklikleriQuery(id), ct);

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPost("is-degisiklikleri")]
        public Task<Guid> IsDegisikligiEkle(Guid id, [FromBody] IsDegisikligiIstegi istek, CancellationToken ct) =>
            sender.Send(new CreateIsDegisikligiCommand(id, istek.Tarih, istek.Gerekce, istek.Satirlar), ct);

        public record IsDegisikligiIstegi(DateOnly Tarih, string Gerekce, List<IsDegisikligiSatirGirdisi> Satirlar);
    }

    [ApiController]
    [Route("api/is-degisiklikleri/{id:guid}")]
    public class IsDegisiklikleriController(ISender sender) : ControllerBase
    {
        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpPut("satirlar")]
        public async Task<IActionResult> Guncelle(Guid id, [FromBody] List<IsDegisikligiSatirGirdisi> satirlar, CancellationToken ct)
        {
            await sender.Send(new GuncelleIsDegisikligiCommand(id, satirlar), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ApproveChanges)]
        [HttpPost("onayla")]
        public async Task<IActionResult> Onayla(Guid id, CancellationToken ct)
        {
            await sender.Send(new OnaylaIsDegisikligiCommand(id), ct);
            return NoContent();
        }

        [Authorize(Policy = Permissions.ManageContracts)]
        [HttpDelete]
        public async Task<IActionResult> Sil(Guid id, CancellationToken ct)
        {
            await sender.Send(new SilIsDegisikligiCommand(id), ct);
            return NoContent();
        }
    }
}
