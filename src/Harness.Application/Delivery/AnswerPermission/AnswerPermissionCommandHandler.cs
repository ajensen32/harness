using Mediator;

namespace Harness.Application.Delivery.AnswerPermission;

public sealed class AnswerPermissionCommandHandler(ToolApprovals approvals) : ICommandHandler<AnswerPermissionCommand, bool>
{
    public ValueTask<bool> Handle(AnswerPermissionCommand request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return ValueTask.FromResult(approvals.Decide(request.ProjectId, request.RequestId, request.Allow));
    }
}
