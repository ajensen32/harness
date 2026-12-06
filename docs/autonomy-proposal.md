# Autonomy controls for discussion

Status is proposed. The existing Supervised, Shadow and Delegated settings stay in place until this design is agreed.

## Start with one project

Put an **Autonomous mode** switch next to the project name. Default it off. Turning it on should open a review of the GitHub identity, repositories, branch and folder limits, capability rules, spending limits and expiry. A shared repository gives no other project permission. A personal approval never applies to an employer account.

Start in **Shadow**. Record what the agent would have done alongside the developer’s actual response. Give each capability three choices, **Never**, **Ask** and **Allow within limits**. The server should check the effective rules just before each action. The model can explain its intent and propose an action. It cannot grant permissions, change evidence or increase its own budget.

| Capability | Initial setting while on | Boundary to review |
| --- | --- | --- |
| Read linked code or tickets | Allow within limits | Named accounts, repositories, allowed paths and read-only tools |
| Answer a question | Ask | Permit exact prior answers separately from making a new judgment |
| Prepare a plan | Allow within limits | Draft only, with paths, exclusions, tests and expected cost |
| Start a cloud task | Ask | Named sandbox, one task at a time, approved file list and model |
| Capture browser screenshots | Ask | Approved local origins or a reviewed HTML revision, no external uploads |
| Request review or retry CI | Ask | Separate model call and CI limits, no changed workflows |
| Change visible UI, copy, public API or behavior | Ask | Show before and after, affected consumers and risk |
| Create a draft PR, publish a comment or update Jira | Ask separately | Preview the destination and exact outgoing content for each write |
| Merge, deploy, change permissions, secrets, billing or production data | Never | Keep unavailable in the first experiment |

A limit on a file list alone cannot prevent user-visible changes. Use the more restrictive rule when capabilities overlap. Block uncertain actions and send an Inbox item with the proposed action, evidence, risk, alternatives and required permission. Prefer separate controls for reading tools and sending data to them. Only enable a tool when the host can enforce its permission boundary.

## Stop, audit and evaluate

Use per-project ceilings for active tasks, time, retries and model calls. Set a global spending ceiling across projects. If cost cannot be bounded, require confirmation. Recheck the policy version, approval expiry, account and branch immediately before each external action. Turning the switch off stops new autonomous actions and invalidates pending authorizations. Show already-running cloud tasks and their cancellation links separately.

The Inbox should group **Needs you** and **Handled while away**. Each entry should include the rule used, revision, actual result and a way to reopen a decision. Do not promise undo for an external write. Offer a compensating action for human review.

## Suggested trials

1. Repeat the same small ticket with direct Copilot, supervised Harness and Shadow. Alternate order and use equivalent fresh tasks. Record active human time for clarification, corrections, review and failed attempts. Compare minutes per accepted change alongside defect escapes, rework, control violations, elapsed time and cost. Keep synthetic agent-only trials out of the human baseline.
2. In a sandbox, inject missing CI, a changed head, a changed decision, an out-of-scope file, a second repository and an unexpected account. Require zero unauthorized dispatches or writes. Replay the same events after restart to detect duplicates.
3. Enable one low-risk capability at a time. Exercise a budget expiry and the off switch during a running job. Record false escalations and compare shadow decisions with human decisions before granting another capability.
4. Have an improvement reviewer group recurring failures using redacted outcomes. Require a failing replay, a successful control and a rollback plan with each suggested change. Keep project content local. Require human approval to promote any shared rule.

## Other features worth trying first

- A review view comparing approved files to actual changes, with links to the exact lines and a reason for every extra path.
- Side-by-side screenshots of the base and proposed revision at identical sizes. Highlight changed regions without publishing either image.
- A context preview showing the decisions, repository revisions, source tickets and omissions that will go into the next prompt. Flag obsolete assumptions before dispatch.
- A short return-to-work digest that opens the next unresolved decision or failed check directly.
