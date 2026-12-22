using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Commands.ReddetHakedis
{
    public class ReddetHakedisCommandValidator : AbstractValidator<ReddetHakedisCommand>
    {
        public ReddetHakedisCommandValidator()
        {
            RuleFor(x => x.HakedisId).NotEmpty();
            RuleFor(x => x.RedNotu).NotEmpty().MaximumLength(1000);
        }
    }
}
