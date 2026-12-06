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

The normal suite skips two explicit live checks. Use a synthetic sandbox only. Execute the [local setup](development.md) first. Confirm the active GitHub login, model allowance, repository and spending authorization before inference. The first command group only reads the supplied PR. The second group makes one paid, short SDK request to a model in the Haiku or Flash family.

```powershell
$env:HARNESS_TEST_PR = 'https://github.com/OWNER/REPOSITORY/pull/NUMBER'
try { dotnet test tests/Harness.Infrastructure.Workspace.Tests --filter Category=GitHubRead }
finally { Remove-Item Env:HARNESS_TEST_PR }

$env:HARNESS_LIVE = '1'
try { dotnet test tests/Harness.Infrastructure.Ai.Tests --filter Category=Live }
finally { Remove-Item Env:HARNESS_LIVE }
```

For a live cloud test use [the walkthrough](workflow.md). Approve one small change on a disposable repository. Record the immutable task ID. Restart after the ID is persisted and verify the same task resumes with no second creation. Compare its PR artifact database ID, repository, number, head and base. Verify actual changed files, tests, and pending or missing check runs. A local test result cannot supply a GitHub check. No automated test may create a paid task by default.

In the browser suite, speech recognition and model responses use synthetic fixtures. Separately check real microphone permission, browser speech processing policy, model vision support and cloud entitlement when those features are available. Review desktop and mobile screenshots under client/test-results. Run [the verification record](templates/verification.md) against the scope of the change.

## Live conversation regression

Use [ChatStreamTests](../tests/Harness.Web.Tests/Delivery/ChatStreamTests.cs) for the HTTP contract and [browser checks](../client/tests/workspace-live.spec.ts) for immediate input clearing, navigation during a turn, safe Markdown, folder selection and multi-repository registration. Browser fixtures simulate provider traffic and the picker. They do not establish desktop access.

For an authorized live test, choose a temporary project directory containing a text file with an invented name. Ask the main chat to read it and give a short answer. During the turn send a unique additional instruction. Verify the returned content, the tool completion, both messages in order, the saved steps after reload and the absence of a cloud submission. Separately exercise user cancellation, project isolation, a stale turn ID and an inaccessible path.

## Decision and screenshot checks

- Run [question tests](../tests/Harness.Domain.Tests/Delivery/QuestionTests.cs) and [parser and capture validation](../tests/Harness.Application.Tests/Delivery/QuestionFormTests.cs). Reject unknown choices, stale answers, invalid numbers, invalid dates, remote URLs and unconfirmed captures.
- Run [HTTP tests](../tests/Harness.Web.Tests/Delivery/DecisionAndScreenshotTests.cs) with an isolated PostgreSQL database. Synthetic agent and image ports isolate the decision, confirmation and project ownership rules. [Playwright](../client/tests/workspace-questions.spec.ts) exercises selection, Other, Inbox and one-click continuation.
- On the Windows desktop, select Local folder. Check the address and search controls, selection, cancellation and request disconnect. Check both root names with [the discovery test](../tests/Harness.Infrastructure.Workspace.Tests/RepositoryRootsTests.cs).
- For an authorized live trial use a synthetic page. Ask the small model for a screenshot of its loopback address, confirm a viewport and open the PNG after reload. For a standalone sandbox PR, verify desktop (1440 × 960) and mobile (390 × 844) images at the reviewed SHA. Compare the actual behavior with acceptance criteria, including keyboard input, invalid data and reset. After a correction require fresh CI and review. Do not count automated trials as measured human minutes.

## One conversation and delegation

1. In an isolated project use a short diagnostic question. Check that it creates a persisted reply with no work items. Refresh during inference and confirm only one final message. Export a request and compare its sources to the saved decisions.
2. Ask for a numbered brief of 50 features with ten tasks over two batches. Confirm 50 distinct IDs with unique meanings against the original brief. Check that missing inventory and malformed responses stop dispatch. Retry and check that no completed batch is repeated. Request one revision and check unrelated plan IDs and versions.
3. Ask one technical and one business question. With only technical delegation enabled, require a reason for the proxy response and leave the business decision open. Explain, defer, resume, switch to Shadow and answer from Inbox. Confirm the same question and one continuation. Verify that pausing, expiring or revoking delegation prevents the next delegated action.
4. Inspect the local tool inventory and compare server names against a synthetic VS Code configuration. Look for secrets in the response. Enable a trusted read-only fixture, test its connection, invoke a known read from chat, then disable it and repeat. Verify the disabled tool does not run. A discovered definition alone is insufficient proof of connection.
5. Run the Improver manually, then enable completion reviews for an isolated project. Inspect the input and result in Agents. Confirm that a finding links to Inbox and repeated Apply fix clicks create one request on the chosen target. Check that the source work stays unchanged. Disable automation and inspect any remaining queue before ending the trial.

See the [proposed comparison trials](autonomy-proposal.md) before testing additional permissions.

## Review and layout regressions

Run [the live activity HTTP test](../tests/Harness.Web.Tests/Delivery/ReviewActivityTests.cs) and [responsive browser checks](../client/tests/responsive-reviews.spec.ts). Confirm that provider text never appears as a live JSON fragment and losing a viewer leaves the review active. Test a clean result, a finding with cited evidence, cancellation, unavailable evidence and an older saved run. Check both tool entry points with long server names, a populated search and both themes. In Chromium, Escape clears a populated search before a subsequent Escape closes the dialog.

## Desktop browser and Settings

Run the desktop host against an isolated test database. Set HARNESS_DESKTOP_TEST to its loopback base URL without a trailing slash. Run **node client/scripts/browser-test.mjs** from the repository root. The script creates a synthetic project, checks a local Copilot inventory with grep, skill previews and Haiku, verifies that Settings has no preference editors, changes tool selection from the Discussion wrench, checks the saved choice back in Settings, and starts two temporary HTTP servers. It verifies browser controls, responsive widths, blocked writes and redirects, and screenshot retrieval. Set HARNESS_LIVE to 1 only when authorized to spend a small Copilot call on the generated check. The .NET live suite also exercises a broken synthetic editor definition and a static review. HARNESS_TEST_PR enables a separate read of a permitted GitHub pull request.

Exercise employer OAuth renewal separately on a managed machine. Test sign-in required, user cancellation, expiry, connection loss and successful refresh. No fixture can prove a real provider issued a credential.
