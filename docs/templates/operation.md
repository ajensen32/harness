# Add a query or command

Choose one area and verb-object operation. This example adds a read endpoint for a project's decision history. It uses the existing store. Each block belongs in its own file under `src/Harness.Application/Delivery/ListDecisions/`.

**ListDecisionsQuery.cs**

```csharp
using Mediator;

namespace Harness.Application.Delivery.ListDecisions;

public sealed record ListDecisionsQuery(Guid ProjectId) : IQuery<string[]>;
```

**ListDecisionsQueryHandler.cs**

```csharp
using Mediator;

namespace Harness.Application.Delivery.ListDecisions;

public sealed class ListDecisionsQueryHandler(IDeliveryStore store)
    : IQueryHandler<ListDecisionsQuery, string[]>
{
    public async ValueTask<string[]> Handle(ListDecisionsQuery query, CancellationToken ct)
    {
        var state = await store.LoadAsync(query.ProjectId, ct);
        return state.Board.Decisions.ToArray();
    }
}
```

**ListDecisionsValidator.cs**

```csharp
using FluentValidation;

namespace Harness.Application.Delivery.ListDecisions;

public sealed class ListDecisionsValidator : AbstractValidator<ListDecisionsQuery>
{
    public ListDecisionsValidator() => RuleFor(x => x.ProjectId).NotEmpty();
}
```

**DeliveryEndpoints.cs** imports the operation namespace. Add to the existing route group.

```csharp
group.MapGet("/{projectId:guid}/decisions",
    (Guid projectId, IMediator mediator, CancellationToken ct) =>
        mediator.Send(new ListDecisionsQuery(projectId), ct));
```

## Add a command

For a mutation, follow the compiled [command](../../src/Harness.Application/Delivery/ConfigureProject/ConfigureProjectCommand.cs), [handler](../../src/Harness.Application/Delivery/ConfigureProject/ConfigureProjectCommandHandler.cs) and [validator](../../src/Harness.Application/Delivery/ConfigureProject/ConfigureProjectValidator.cs). Use `ICommand<TResult>`, `ICommandHandler<TCommand, TResult>` and a POST, PUT or DELETE binding that matches the operation. Read the expected version, apply a domain transition, save once and translate failures at the web boundary.

The [RecordAttention](../../src/Harness.Application/Delivery/RecordAttention) operation is a full example. The core of a new write operation has the following shape. Give each type its own file. Copy imports from the linked files and put all three types in the same area and operation namespace.

```csharp
// RecordAttentionCommand.cs
public sealed record RecordAttentionCommand(Guid ProjectId, long Version, Guid ItemId, int? Minutes)
    : ICommand<WorkspaceState>;

// RecordAttentionValidator.cs
public sealed class RecordAttentionValidator : AbstractValidator<RecordAttentionCommand>
{
    public RecordAttentionValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Minutes).NotNull().InclusiveBetween(0, 100000);
    }
}

// RecordAttentionCommandHandler.cs
public sealed class RecordAttentionCommandHandler(IDeliveryStore store)
    : ICommandHandler<RecordAttentionCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(RecordAttentionCommand request, CancellationToken ct)
    {
        var state = await store.CurrentAsync(request.ProjectId, request.Version, ct);
        state.Board.Find(request.ItemId).RecordAttention(request.Minutes!.Value);
        return await store.SaveAsync(state, ct);
    }
}

// DeliveryEndpoints.cs
group.MapPost("/attention", (RecordAttentionCommand message, IMediator mediator, CancellationToken ct) =>
    mediator.Send(message, ct));
```

For this example, a missing minute count returns 400, a stale version returns 409 and a valid value of zero must survive a reload. The domain rejects a time correction on an unfinished item.

Use route/body DTOs when necessary to avoid binding an authority-bearing field from the wrong source. Serve validation problems as 400 and stale writes as 409. Extend the area client and cover valid, invalid and stale requests through the real pipeline. Regenerate the [reference](../reference.md).
