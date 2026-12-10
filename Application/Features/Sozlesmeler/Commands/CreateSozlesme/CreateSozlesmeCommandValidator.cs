using FluentValidation;

namespace Application.Features.Sozlesmeler.Commands.CreateSozlesme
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
            RuleFor(x => x.TeminatOrani).InclusiveBetween(0, 1);
            RuleFor(x => x.KdvOrani).InclusiveBetween(0, 1);
            RuleFor(x => x.KdvTevkifatOrani).InclusiveBetween(0, 1);
        }
    }
}
