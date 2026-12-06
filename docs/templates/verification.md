# Verification record

## Expected behavior

Name the caller, the precondition, one observable success and one unacceptable result. Identify which state must survive a restart.

## Evidence

| Layer | Test and fixture | Observation | Status |
|---|---|---|---|
| Domain | Invalid revision or dependency | No state transition | Pending |
| Application | Fake port with cancellation and failure | Correct arguments and no duplicate side effect | Pending |
| Persistence | Two real contexts against a disposable database | Version conflict and stored state | Pending |
| HTTP | WebApplicationFactory | Success plus 400 and 409 with safe messages | Pending |
| Browser | Native controls, narrow and desktop layouts | Keyboard, retry, reload and evidence | Pending |
| Provider | Synthetic approved live run | Identity, model, immutable ID, head and checks | Pending |

Replace each row with the actual observation or mark it inapplicable. Include commands, tested revision, isolation, cleanup, known limitations and rollback. A stub is evidence of handling a response. A live claim requires a live observation. Do not commit raw responses, private IDs, session logs or user material.
