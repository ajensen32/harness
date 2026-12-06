---
name: harness-postgres
description: Change an EF Core mapping, query or migration in Harness.
---

# Harness postgres

Read docs/development.md. Keep context, mappings and Npgsql details in Infrastructure.Persistence. With the local connection configured, run `dotnet ef migrations add Name --project src/Harness.Infrastructure.Persistence --startup-project src/Harness.Web`. Inspect the SQL and snapshot. Exercise migration from the previous schema, including existing rows when applicable. Test concurrent writes with separate contexts in isolated databases. Never target an existing workspace for destructive tests.

See [the engineering guide](../../../docs/README.md) for current commands and related policies.

Use the [store, row and configuration templates](../../../docs/templates/persistence.md). Read the [storage decision](../../../docs/adr/0002-storage.md) before changing aggregate ownership.
