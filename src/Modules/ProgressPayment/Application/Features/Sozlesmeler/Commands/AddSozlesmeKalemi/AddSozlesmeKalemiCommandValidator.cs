using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Sozlesmeler.Commands.AddSozlesmeKalemi
{
    public class AddSozlesmeKalemiCommandValidator : AbstractValidator<AddSozlesmeKalemiCommand>
    {
        public AddSozlesmeKalemiCommandValidator()
        {
            RuleFor(x => x.SozlesmeId).NotEmpty();
            RuleFor(x => x.PozNo).NotEmpty().MaximumLength(50);
            RuleFor(x => x.Tanim).NotEmpty().MaximumLength(500);
            RuleFor(x => x.Birim).NotEmpty().MaximumLength(20);
            RuleFor(x => x.Miktar).GreaterThan(0);
            RuleFor(x => x.BirimFiyat).GreaterThan(0);
        }
    }
}
