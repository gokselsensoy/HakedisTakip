using BuildingBlocks.Application.Messaging;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Catalog.Contracts;
using Modules.Catalog.Domain;
using Modules.Catalog.Persistence;

namespace Modules.Catalog.Features;

/// <summary>Firma henüz kendi profilini kaydetmediyse varsayılan kurallar döner.</summary>
public record GetMeasurementRulesQuery : IRequest<MeasurementRules>;

internal class GetMeasurementRulesQueryHandler(IMeasurementRules rules) : IRequestHandler<GetMeasurementRulesQuery, MeasurementRules>
{
    public Task<MeasurementRules> Handle(GetMeasurementRulesQuery request, CancellationToken cancellationToken) => rules.GetAsync(cancellationToken);
}

public record SaveMeasurementRulesCommand(MeasurementRules Rules) : ICommand;

public class SaveMeasurementRulesCommandValidator : AbstractValidator<SaveMeasurementRulesCommand>
{
    public SaveMeasurementRulesCommandValidator()
    {
        RuleFor(x => x.Rules).NotNull().ChildRules(r =>
        {
            r.RuleFor(x => x.Name).NotEmpty().MaximumLength(MeasurementRuleProfile.NameMaxLength);
            r.RuleFor(x => x.Source).MaximumLength(MeasurementRuleProfile.SourceMaxLength);
            r.RuleFor(x => x.Source).NotEmpty().When(x => x.IsVerified).WithMessage("Doğrulandı işaretlemek için kaynağı yazın.");
            r.RuleFor(x => x.WallOpeningThreshold).InclusiveBetween(0, 100);
            r.RuleFor(x => x.DeviationTolerancePercent).InclusiveBetween(0, 100);
            r.RuleFor(x => x.Rebar).NotNull().ChildRules(d =>
            {
                d.RuleFor(x => x.Footing).InclusiveBetween(0, 1000);
                d.RuleFor(x => x.Column).InclusiveBetween(0, 1000);
                d.RuleFor(x => x.Beam).InclusiveBetween(0, 1000);
                d.RuleFor(x => x.Slab).InclusiveBetween(0, 1000);
                d.RuleFor(x => x.Wall).InclusiveBetween(0, 1000);
                d.RuleFor(x => x.Other).InclusiveBetween(0, 1000);
            });
        });
    }
}

internal class SaveMeasurementRulesCommandHandler(CatalogDbContext context) : IRequestHandler<SaveMeasurementRulesCommand>
{
    public async Task Handle(SaveMeasurementRulesCommand request, CancellationToken cancellationToken)
    {
        if (await context.MeasurementProfiles.SingleOrDefaultAsync(cancellationToken) is { } profile) profile.Update(request.Rules);
        else context.MeasurementProfiles.Add(MeasurementRuleProfile.Create(request.Rules));
        await context.SaveChangesAsync(cancellationToken);
    }
}

internal class MeasurementRulesReader(CatalogDbContext context) : IMeasurementRules
{
    public async Task<MeasurementRules> GetAsync(CancellationToken cancellationToken = default) =>
        (await context.MeasurementProfiles.AsNoTracking().SingleOrDefaultAsync(cancellationToken))?.ToRules() ?? MeasurementRuleProfile.Default;
}
