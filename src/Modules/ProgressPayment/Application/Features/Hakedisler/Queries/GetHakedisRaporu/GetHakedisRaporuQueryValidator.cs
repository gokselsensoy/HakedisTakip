using FluentValidation;

namespace Modules.ProgressPayment.Application.Features.Hakedisler.Queries.GetHakedisRaporu
{
    public class GetHakedisRaporuQueryValidator : AbstractValidator<GetHakedisRaporuQuery>
    {
        public GetHakedisRaporuQueryValidator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Format).IsInEnum();
        }
    }
}
