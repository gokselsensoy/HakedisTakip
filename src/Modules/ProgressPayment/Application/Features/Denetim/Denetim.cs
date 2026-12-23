using BuildingBlocks.Application.Pagination;
using FluentValidation;
using MediatR;
using Modules.ProgressPayment.Application.Abstractions.QueryRepositories;

namespace Modules.ProgressPayment.Application.Features.Denetim;

public record DenetimKaydiDto(long Sira, DateTime Zaman, string KullaniciAdi, string Islem, Guid? KayitId, string Veri, string Hash);

public class GetDenetimKayitlariQuery : PaginatedRequest, IRequest<PaginatedResponse<DenetimKaydiDto>>
{
    /// <summary>Hakediş, sözleşme veya iş değişikliği kimliği.</summary>
    public Guid? KayitId { get; set; }
}

public class GetDenetimKayitlariQueryHandler(IYardimciQueryRepository sorgular) : IRequestHandler<GetDenetimKayitlariQuery, PaginatedResponse<DenetimKaydiDto>>
{
    public Task<PaginatedResponse<DenetimKaydiDto>> Handle(GetDenetimKayitlariQuery request, CancellationToken cancellationToken) =>
        sorgular.GetDenetimKayitlariAsync(request, cancellationToken);
}

/// <param name="IlkBozukSira">Zincirin koptuğu ilk kayıt; zincir sağlamsa null.</param>
public record DenetimDogrulamaDto(bool Gecerli, long KayitSayisi, long? IlkBozukSira);

/// <summary>Firmanın bütün denetim zincirini baştan hesaplar.</summary>
public record DogrulaDenetimZinciriQuery : IRequest<DenetimDogrulamaDto>;

public class DogrulaDenetimZinciriQueryHandler(IYardimciQueryRepository sorgular) : IRequestHandler<DogrulaDenetimZinciriQuery, DenetimDogrulamaDto>
{
    public Task<DenetimDogrulamaDto> Handle(DogrulaDenetimZinciriQuery request, CancellationToken cancellationToken) => sorgular.DogrulaDenetimAsync(cancellationToken);
}
