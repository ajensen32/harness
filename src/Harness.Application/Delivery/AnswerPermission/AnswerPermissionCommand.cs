using Mediator;

namespace Harness.Application.Delivery.AnswerPermission;

public sealed record AnswerPermissionCommand(Guid ProjectId, Guid RequestId, bool Allow) : ICommand<bool>;
