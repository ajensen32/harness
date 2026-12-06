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

## Live checks

The standard suite skips two opt-in tests. Run the following from the repository root in PowerShell 7 with a local debug build and a desktop login. The first check reads an accessible PR. The next checks consume personal subscription usage. They use a synthetic calculator and do not submit cloud tasks.

```powershell
$env:HARNESS_TEST_PR = 'https://github.com/ajensen32/harness/pull/9'
dotnet test tests/Harness.Infrastructure.Workspace.Tests --filter Category=GitHubRead
Remove-Item Env:HARNESS_TEST_PR
$env:HARNESS_LIVE = '1'
dotnet test tests/Harness.Infrastructure.Ai.Tests --filter Category=Live
pwsh -NoProfile -File scripts/live-smoke.ps1
Remove-Item Env:HARNESS_LIVE
```

The native browser smoke needs local PostgreSQL on the default Compose port, .env, a built client, Chromium and the Windows Debug web executable. Run the desktop launcher first to build them, install Chromium per [development](development.md) and make the Codex CLI available on the calling shell's PATH. The smoke creates a disposable Git repository, test database and web host on port 15189. It asserts the diff, records acceptance and independently executes the changed code. The container browser suite uses a simulated permission callback. A separate HTTP test exercises the real permission broker.

For a live cloud check, use an approved disposable repository. Confirm the account and base branch, authorize one tiny change, verify the recorded ID with the provider, compare the returned PR head to GitHub and inspect CI before acceptance. Record permission behavior and any interruption separately. Local SDK transport, mocked remote transitions and GitHub REST reads cannot establish cloud execution.
