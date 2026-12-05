using FluentValidation;

namespace Harness.Application.Delivery.ListPermissions;

public sealed class ListPermissionsValidator : AbstractValidator<ListPermissionsQuery>
{
    public ListPermissionsValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
    }
}
