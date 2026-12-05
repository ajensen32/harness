# Verification matrix

Run [the local commands](development.md) first. The automated workflow runs on pull requests and main. A missing dependency is an unverified check.

| Change | Evidence required |
| --- | --- |
| Domain | Direct boundary and invalid-state tests |
| Application | Handler output, port arguments, cancellation and invalid input through Mediator |
| Persistence | Real PostgreSQL migration, uniqueness under concurrent writes, read from another context and prior-schema evidence when applicable |
| AI | Local SDK transport, cancellation, synthetic failures and permission boundaries. Record live inference and cloud execution separately |
| Web | HTTP success and failure status, Problem Details, real dispatch and stored state |
| React | Type check, production build, Playwright interactions and relevant mobile and desktop screenshots with fabricated data |
| Structure | Architecture suite for direct references, test projects and operation layout |
| Documentation | Generated reference check, local Markdown links and human review of changed instructions |

Run `node scripts/reference.mjs --write` after changing skills, projects, operations or migrations. Inspect the diff and run `node scripts/reference.mjs`. The check covers generated inventory and file links. A human still reviews whether a prose claim matches the code and the checks actually run.

Use one reproducible failing assertion before correcting a regression. Record untested branches and unknown provider behavior. CI has no personal credentials and must never initiate a real cloud task.
