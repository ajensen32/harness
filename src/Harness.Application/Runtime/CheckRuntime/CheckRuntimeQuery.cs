using Mediator;

namespace Harness.Application.Runtime.CheckRuntime;

public sealed record CheckRuntimeQuery(string Runtime) : IQuery<bool>;
