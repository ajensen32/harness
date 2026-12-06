using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.SignIn;

public sealed record SignInCommand(bool Interactive) : ICommand<bool>;
