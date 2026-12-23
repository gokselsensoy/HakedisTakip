using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.CreateSozlesme
{
    public class CreateSozlesmeCommandValidator : AbstractValidator<CreateSozlesmeCommand>
    {
        public CreateSozlesmeCommandValidator()
        {
            RuleFor(x => x.ProjeId).NotEmpty();
            RuleFor(x => x.TaseronId).NotEmpty();
            RuleFor(x => x.SozlesmeNo).NotEmpty().MaximumLength(50);
            RuleFor(x => x.Konu).NotEmpty().MaximumLength(500);
            RuleFor(x => x.SozlesmeTarihi).NotEmpty();
            RuleFor(x => x.Profil).NotNull();
            RuleFor(x => x.Profil).ChildRules(p =>
            {
                p.RuleFor(x => x.Mod).IsInEnum();
                p.RuleFor(x => x.AliciTuru).IsInEnum();
                p.RuleFor(x => x.KdvOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.KdvTevkifatOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.TevkifatKodu).MaximumLength(10);
                p.RuleFor(x => x.TevkifatEsigiKdvDahil).GreaterThanOrEqualTo(0);
                p.RuleFor(x => x.StopajOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.DamgaVergisiOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.TeminatOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.AvansTutari).GreaterThanOrEqualTo(0);
                p.RuleFor(x => x.AvansMahsupKatsayisi).InclusiveBetween(1, 5);
                p.RuleFor(x => x.GunlukGecikmeCezasiOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.GecikmeCezasiTavanOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.FiyatFarkiTeminatOrani).InclusiveBetween(0, 1);
                p.RuleFor(x => x.IsArtisiLimitOrani).InclusiveBetween(0, 1);
            }).When(x => x.Profil is not null);
        }
    }
}
