using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisler
{
    public class GetHakedislerQueryValidator : AbstractValidator<GetHakedislerQuery>
    {
        public GetHakedislerQueryValidator()
        {
            RuleFor(x => x.SozlesmeId).NotEmpty();
            RuleFor(x => x.PageNumber).GreaterThan(0);
            RuleFor(x => x.PageSize).GreaterThan(0);
        }
    }
}
