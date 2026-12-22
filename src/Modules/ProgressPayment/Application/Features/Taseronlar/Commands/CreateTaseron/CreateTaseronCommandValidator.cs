using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Taseronlar.Commands.CreateTaseron
{
    public class CreateTaseronCommandValidator : AbstractValidator<CreateTaseronCommand>
    {
        public CreateTaseronCommandValidator()
        {
            RuleFor(x => x.Unvan).NotEmpty().MaximumLength(250);
            RuleFor(x => x.VergiNo).NotEmpty().Matches(@"^\d{10,11}$")
                .WithMessage("Vergi no 10, TCKN 11 haneli ve sadece rakamlardan oluşmalıdır.");
            RuleFor(x => x.YetkiliKisi).MaximumLength(150);
            RuleFor(x => x.Telefon).MaximumLength(30);
            RuleFor(x => x.Eposta).MaximumLength(150).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Eposta));
        }
    }
}
