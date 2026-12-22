using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.GirKumulatifMiktarlar
{
    public class GirKumulatifMiktarlarCommandValidator : AbstractValidator<GirKumulatifMiktarlarCommand>
    {
        public GirKumulatifMiktarlarCommandValidator()
        {
            RuleFor(x => x.HakedisId).NotEmpty();
            RuleFor(x => x.Kalemler).NotEmpty();
            RuleFor(x => x.Kalemler)
                .Must(k => k.Select(i => i.HakedisKalemiId).Distinct().Count() == k.Count)
                .WithMessage("Aynı kalem birden fazla kez gönderilemez.");
            RuleForEach(x => x.Kalemler).ChildRules(k =>
            {
                k.RuleFor(i => i.HakedisKalemiId).NotEmpty();
                k.RuleFor(i => i.KumulatifMiktar).GreaterThanOrEqualTo(0);
            });
        }
    }
}
