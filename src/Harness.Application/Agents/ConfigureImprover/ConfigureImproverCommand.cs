using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ConfigureImprover;

public sealed record ConfigureImproverCommand(Guid ProjectId, bool Enabled, string Model) : ICommand<ImproverSettings>;
