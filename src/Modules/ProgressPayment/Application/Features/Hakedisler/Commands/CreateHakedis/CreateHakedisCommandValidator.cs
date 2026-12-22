using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.CreateHakedis
{
    public class CreateHakedisCommandValidator : AbstractValidator<CreateHakedisCommand>
    {
        public CreateHakedisCommandValidator()
        {
            RuleFor(x => x.SozlesmeId).NotEmpty();
            RuleFor(x => x.DonemBaslangic).NotEmpty();
            RuleFor(x => x.DonemBitis).NotEmpty().GreaterThanOrEqualTo(x => x.DonemBaslangic);
        }
    }
}
