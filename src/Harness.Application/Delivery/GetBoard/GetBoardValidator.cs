using FluentValidation;

namespace Harness.Application.Delivery.GetBoard;

public sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    public GetBoardValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
    }
}
