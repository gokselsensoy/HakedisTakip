using FluentValidation;

namespace Application.Features.Projeler.Commands.CreateProje
{
    public class CreateProjeCommandValidator : AbstractValidator<CreateProjeCommand>
    {
        public CreateProjeCommandValidator()
        {
            RuleFor(x => x.Kod).NotEmpty().MaximumLength(30);
            RuleFor(x => x.Ad).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Konum).MaximumLength(300);
        }
    }
}
