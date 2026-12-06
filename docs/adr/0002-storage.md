# ADR 0002 · Local relational identity and versioned boards

Accepted. Project names disambiguate registrations that share the same normalized primary repository. An empty name preserves existing uniqueness. Additional repository links, roles, folder limits and decisions are owned by the project's versioned board. Separate applications can refer to the same repository without sharing conversation state.

Each area has its own store contract and EF implementation. Keep one `HarnessDbContext` and separate entity configurations. Read-only views use untracked queries. Writes check database constraints and the original version. Follow the [store template](../templates/persistence.md).

A JSONB board is a simple single-user transaction boundary. It means unrelated board updates can conflict. Overview currently reads boards into the host and returns projections. History and agent runs use [a separate journal](0006-delegated-workflow.md). Normalize links, attempts and overview projections before concurrent hosting. A single worker serializes writers across linked repositories today.

For rollback, stop dispatch and reconcile existing remote IDs first. Back up the local database. Before downgrading NamedApplications, identify duplicate primary repositories and preserve names. A downgrade recreates the old unique index and cannot represent every new registration. Prefer restoring the pre-upgrade backup after saving any new review data.

## Configuration and options

Name configuration types after their consumer. [DeliveryWorkerOptions](../../src/Harness.Web/Delivery/DeliveryWorkerOptions.cs) belongs with the hosted worker. Bind a dedicated section and validate ranges at startup in [Program.cs](../../src/Harness.Web/Program.cs). Keep default values in one place. Secrets belong in local environment variables or the platform credential store. Never return them in a settings response.
