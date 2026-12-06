using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.SignIn;

public sealed class SignInCommandHandler(ICopilotLogin login) : ICommandHandler<SignInCommand, bool>
{
    public async ValueTask<bool> Handle(SignInCommand r, CancellationToken ct)
    {
        return await login.ConnectAsync(ct);
    }
}
