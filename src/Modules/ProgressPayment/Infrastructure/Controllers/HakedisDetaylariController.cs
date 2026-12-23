using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Security;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Application.Tenancy;
using BuildingBlocks.Infrastructure.Files;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;
using Modules.ProgressPayment.Application.Features.Hakedisler.Commands;
using Modules.ProgressPayment.Domain.Entities.Dosyalar;
using Modules.ProgressPayment.Domain.Entities.Hakedisler;
using Modules.ProgressPayment.Domain.Enums;
using Modules.ProgressPayment.Infrastructure.Files;

namespace Modules.ProgressPayment.Infrastructure.Controllers
{
    /// <summary>Hakedişin metraj cetveli, fiyat farkı ve ek dosyaları.</summary>
    [ApiController]
    [Route("api/hakedisler/{id:guid}")]
    public class HakedisDetaylariController(ISender sender) : ControllerBase
    {
        private const long EnBuyukDosya = 20 * 1024 * 1024;

        // İçerik türü istemciden alınmaz; tarayıcıda çalışabilecek türler (html, svg) kabul edilmez.
        private static readonly Dictionary<string, string> KabulEdilenTurler = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".dwg"] = "application/acad",
            [".zip"] = "application/zip"
        };

        [Authorize(Policy = Permissions.EnterQuantities)]
        [HttpPut("kalemler/{kalemId:guid}/metraj")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> KaydetMetraj(Guid id, Guid kalemId, [FromBody] List<MetrajGirdisi> satirlar, CancellationToken ct)
        {
            await sender.Send(new KaydetMetrajCommand(id, kalemId, satirlar), ct);
            return NoContent();
        }

        /// <summary>Metraj dosyasını okur ama kaydetmez; dönen satırlar ekranda gözden geçirilip kaydedilir.</summary>
        [Authorize(Policy = Permissions.EnterQuantities)]
        [HttpPost("metraj-dosyasi")]
        [RequestSizeLimit(EnBuyukDosya)]
        public async Task<List<MetrajGirdisi>> OkuMetrajDosyasi(IFormFile file, CancellationToken ct) =>
            MetrajDosyasi.Oku(await file.BellegeAl(ct), file.FileName);

        [Authorize(Policy = Permissions.EnterQuantities)]
        [HttpPost("fiyat-farki")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> HesaplaFiyatFarki(Guid id, CancellationToken ct)
        {
            await sender.Send(new HesaplaFiyatFarkiCommand(id), ct);
            return NoContent();
        }

        /// <summary>Ataşman, tutanak veya başka bir kanıt dosyası ekler.</summary>
        [Authorize(Policy = Permissions.AttachFiles)]
        [HttpPost("dosyalar")]
        [RequestSizeLimit(EnBuyukDosya)]
        public async Task<Guid> EkleDosya(Guid id, IFormFile file, [FromForm] EkDosyaTuru tur, [FromForm] Guid? kalemId, [FromForm] Guid? kesintiId,
            [FromServices] IFileStorage depo, [FromServices] ICurrentTenant tenant, CancellationToken ct)
        {
            if (!KabulEdilenTurler.TryGetValue(Path.GetExtension(file.FileName), out var icerikTuru))
                throw TableFile.Invalid("Dosya", "Bu dosya türü kabul edilmiyor. Kabul edilenler: " + string.Join(", ", KabulEdilenTurler.Keys));

            await using var icerik = file.OpenReadStream();
            var kayit = await depo.SaveAsync(tenant.Id!.Value, icerik, ct);
            try
            {
                return await sender.Send(new EkleEkDosyaCommand(id, kalemId, kesintiId, tur, Path.GetFileName(file.FileName), icerikTuru,
                    kayit.Size, kayit.Sha256, kayit.Key), ct);
            }
            catch
            {
                await depo.DeleteAsync(kayit.Key, CancellationToken.None);
                throw;
            }
        }

        [HttpGet("dosyalar/{dosyaId:guid}")]
        public async Task<IActionResult> IndirDosya(Guid id, Guid dosyaId,
            [FromServices] IYardimciQueryRepository sorgular, [FromServices] IFileStorage depo, CancellationToken ct)
        {
            var dosya = await sorgular.GetEkDosyaAsync(id, dosyaId, ct) ?? throw new NotFoundException(nameof(EkDosya), dosyaId);
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(await depo.OpenAsync(dosya.DepoAnahtari, ct), dosya.IcerikTuru, dosya.Ad); // ad verildiği için her zaman indirilir
        }

        [Authorize(Policy = Permissions.AttachFiles)]
        [HttpDelete("dosyalar/{dosyaId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> SilDosya(Guid id, Guid dosyaId, [FromServices] IFileStorage depo, CancellationToken ct)
        {
            await depo.DeleteAsync(await sender.Send(new SilEkDosyaCommand(id, dosyaId), ct), CancellationToken.None);
            return NoContent();
        }
    }

    internal static class FormFileExtensions
    {
        public static async Task<MemoryStream> BellegeAl(this IFormFile file, CancellationToken ct)
        {
            var bellek = new MemoryStream();
            await file.CopyToAsync(bellek, ct);
            bellek.Position = 0;
            return bellek;
        }
    }
}
