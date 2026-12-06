# First change in Harness

Run [the native host](development.md) for access to your desktop sign-ins and checkouts. Open [Harness](http://127.0.0.1:5187) and use **Runtime** to confirm which accounts and extensions are visible. The transport test does not spend a model turn. A successful transport test alone does not establish model or cloud access.

## Try a small personal project

1. Choose **Add project → Local**. Select a trusted Git checkout, or enter an absolute path and click **Scan**. Use a repository with at least one commit. Enter its purpose, save, open the project card and choose **Open workspace**.
2. In **Discussion**, check the planning account. For example, ask “What constraints do we need to agree on before adding a subtraction function?” Use **Ask agent** to clarify the requirement. Turn important answers into explicit records with **Save decision**, such as “Keep the existing public interface and use no new dependencies.”
3. Enter “Add a subtraction function and verify that nine minus four equals five. Keep this to one reviewable change.” Select **Draft plan**. Inspect the scope, acceptance check and dependencies in **Work plan**. Revise unclear tasks before approval. You can also add a task manually.
4. Select **Codex · Local worktree** for a personal test or **Prepare local worktree only** to work by hand. **Approve and queue** authorizes that task on the selected target. Git starts a new branch from the current commit. Unsaved and uncommitted changes in your checkout stay there.
5. Keep the project open for Copilot tool requests. Read the full command, target and arguments. Choose **Deny** or **Allow once**. A request expires after two minutes. This prompt only covers requests forwarded by the Copilot SDK. The Codex CLI has its own sandbox and tool configuration.
6. Open **Review evidence**, inspect the actual files and run the acceptance checks. Use **Refresh evidence** after manual changes. Git shows untracked names separately, so inspect their contents in the displayed worktree. The optional AI review sends evidence to the selected planning account. Use **Request a revision** for corrections or **Accept result** to record your decision.

Acceptance does not commit, merge, push, delete a worktree or deploy. Integrate changes into the next task’s base first. A local worker leaves edits in the displayed worktree, normally under `%LOCALAPPDATA%\Harness\worktrees`. Open that directory in your editor, review, commit and integrate with your usual Git workflow. Keep the branch until the change is safely integrated.

## Use GitHub at work

Use only an employer-authorized computer, account, repository and provider for employer material. Keep personal and work databases separate. Verify the GitHub account in **Add project → GitHub** and the Copilot sign-in under **Runtime**. GitHub repository access and Copilot entitlement are separate.

- **Local** associates a folder and reads its GitHub origin when present. Use this option for both local and cloud targets. A plain folder supports discussion and planning. Git worktrees require a committed repository. Local-only projects have no cloud execution targets.
- **GitHub** lists accessible github.com repositories using the current GitHub CLI or credential helper. **Manual** accepts an unverified owner/name. Neither downloads a checkout. A project is unique by repository, so register its local copy first if you need local workers.
- Select **GitHub Copilot** for discussion and **GitHub Copilot Cloud** for approved implementation. The SDK requests a remote session and the worker asks for a draft PR. Ensure the remote base exists and contains prerequisite changes. When Copilot returns a matching PR URL, Harness attempts to read the head SHA, patches and checks. You can also enter a PR number and refresh. Verify the actual head, scope, tests and approvals on GitHub before merging.
- **Codex Cloud · Personal** uses the experimental Codex CLI and requires a matching cloud environment ID. Verify the environment yourself. This route neither grants Copilot access nor guarantees a GitHub PR. Cloud jobs can consume subscription allowances.

## When plans change

A new decision supersedes drafts and queued work. Started work may still finish, but approval of an outdated result requires revision. A revision preserves the old item and redirects dependent drafts. If a task is blocked, check its worktree and remote ID before submitting another. Closing this page does not cancel an active worker. Stopping Harness cannot cancel a job already submitted to a provider.

The **Inbox** counts accepted, blocked and superseded items. It shows start-to-acceptance time by worker, including human review time. Two similar outcomes from the same worker produce a proposal with supporting tasks, a verification step and a rollback condition. Dismissing a suggestion leaves its evidence recorded. Two new examples can trigger another proposal. It never edits Harness or another repository automatically.
