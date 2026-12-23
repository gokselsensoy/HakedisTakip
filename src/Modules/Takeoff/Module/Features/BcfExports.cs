using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Services;
using BuildingBlocks.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Persistence;
using Modules.Takeoff.Reports;

namespace Modules.Takeoff.Features;

/// <summary>Modeldeki eksik ve şüpheli elemanlar; BaseId verilirse o revizyondan bu yana değişenler. Tasarımcı BIM programında açar.</summary>
public record GetBcfQuery(Guid RevisionId, Guid? BaseId, DateOnly? PriceDate) : IRequest<(byte[] Content, string FileName)>;

internal class GetBcfQueryHandler(TakeoffService takeoff, TakeoffDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<GetBcfQuery, (byte[], string)>
{
    public async Task<(byte[], string)> Handle(GetBcfQuery request, CancellationToken cancellationToken)
    {
        // Fiyat dosyaya yazılmaz; tarih, modeldeki poz kodunun listede aranması için gerekir.
        var date = request.PriceDate ?? GetTakeoffQueryHandler.Today;
        ModelRevision revision;
        List<BcfTopic> topics;
        string suffix;
        if (request.BaseId is { } baseId)
        {
            var diff = await takeoff.DiffAsync(baseId, request.RevisionId, date, cancellationToken);
            (revision, topics, suffix) = (diff.Target, BcfTopics.Of(diff), $"{diff.Base.Label}-{diff.Target.Label}");
        }
        else
        {
            (revision, var result, _) = await takeoff.CalculateAsync(request.RevisionId, date, cancellationToken);
            (topics, suffix) = (BcfTopics.Of(revision, result), revision.Label);
        }
        if (topics.Count == 0)
            throw new DomainException(request.BaseId is null ? "Modelde bildirilecek eksik veya uyarı yok." : "İki revizyon arasında değişen eleman yok.", ErrorCodes.DomainRuleViolation);

        var model = await context.Models.AsNoTracking().FirstAsync(m => m.Id == revision.ModelId, cancellationToken);
        return (BcfFile.Create(currentUser.FullName ?? "HakedisTakip", topics), $"{model.Name}_{suffix}.bcf");
    }
}
