using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.AddHakedisKesintisi
{
    public class AddHakedisKesintisiCommandValidator : AbstractValidator<AddHakedisKesintisiCommand>
    {
        public AddHakedisKesintisiCommandValidator()
        {
            RuleFor(x => x.HakedisId).NotEmpty();
            RuleFor(x => x.Tur).IsInEnum();
            RuleFor(x => x.Aciklama).NotEmpty().MaximumLength(500);
            RuleFor(x => x.Tutar).GreaterThan(0);
        }
    }
}
