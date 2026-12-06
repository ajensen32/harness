# ADR 0001 · Name code by business area and operation

Accepted. A feature must be locatable from an HTTP endpoint without knowing a screen name. Use singular verb-object operation names in PascalCase, stable area nouns such as Projects and Delivery and a file named for its primary type.

- Domain owns entities, value types and transition rules. No EF or SDK types.
- Application references Domain. Each operation has its own directory under `Area/Operation`. Put `OperationCommand.cs` or `OperationQuery.cs`, the corresponding `OperationCommandHandler.cs` or `OperationQueryHandler.cs`, and `OperationValidator.cs` together. Keep one public message per file. Follow the [operation template](../templates/operation.md).
- Infrastructure.Ai, Infrastructure.Workspace and Infrastructure.Persistence each reference Application. Use purpose-specific contracts at area level. SDK types stay in Ai. EF stays in Persistence, except Web's private EF design-time dependency.
- Web composes services and groups routes in `Area/AreaEndpoints.cs`. It owns HTTP binding, response codes and exception mapping. Handlers receive cancellation tokens and never depend on HTTP.
- Tests mirror production project and area. Use `TypeTests.cs` and behavior-oriented method names. Architecture tests enforce assembly references, validators and file placement.

The extra message files make navigation predictable. Reconsider the structure if a new business boundary needs independent deployment. Do not add a project merely for a screen.
