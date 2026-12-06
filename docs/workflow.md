# First change

1. Run the [desktop launcher](development.md). In Settings, verify the account, refresh model and tool discovery, and test transport if needed. A CLI login, repository access and paid cloud permission are separate. Settings offers browser sign-in on supported Windows installations.
2. On Home choose Add project. Search GitHub and select repositories, or enter owner/name and press Enter to add one manually. The first selection is primary. Alternatively, choose Local folder to browse Windows or paste a path, or start from an Idea. Give projects different names to reuse a primary repository. An Idea needs a linked GitHub target before cloud work. New projects start without permissions to publish autonomously.
3. Open the project and choose Project settings. Record shared contracts, preferred skill names, linked repository roles and allowed folders. For a shared deployment repository use a relative folder such as `apps/billing`. A link shares access to a source target, never a second project's decisions.
4. Send a message in Discussion. The primary chooses between answering, research, clarification and planning. Use the wrench to select tools. Enter sends and Shift+Enter inserts a newline. Attach up to four UTF-8 text or code files, PNG, JPEG or WebP images totaling at most 5 MiB. Text files must be at most 100,000 characters each. Dictation uses browser speech recognition, which may transmit audio to a browser service. Use Windows voice typing if the browser cannot support it.
5. Save a decision or answer a question in the project Inbox. Check the file list, scope, exclusions, dependencies and tests. Add a draft manually if desired. Cloud approval requires exact relative file paths. Scope additions require a revised draft. The brief sent to GitHub includes approved task fields. Put every necessary requirement in these fields.
6. Approve one eligible cloud task. Review the repository, model and account before confirming. The default branch and commit are resolved at approval. A changed base blocks submission. A paid task can create a draft PR. Signing out or pausing the host does not cancel a remote task.
7. Review evidence and independent findings. A GitHub workflow may require human approval. Use Refresh evidence after checks finish, or after a reviewed prerequisite merges. A missing check remains incomplete. Draft delivery ends with acceptance. Merge requires a separate policy grant. Deployment is unavailable. Expand **Time spent** to correct the optional estimate. It counts short intervals between interactions in the task and excludes long idle gaps. Add planning or rework elsewhere manually. Analytics uses recorded effort per accepted change.

## Moving around the workspace

Home shows the last project opened in this browser. Choose Resume to return to it. Select a total to open the corresponding Inbox, filtered Activity list or Analytics view. The sidebar can collapse to icons. On phones use Menu to switch projects. Settings stays below the project list.

Use **Plans & files** to open the project inspector. The **Workflow** control beside the project tabs shows or hides the trace and project context. On smaller screens it opens a separate panel. Escape closes the panel and returns focus to the control. Switching panels keeps unsent text in memory. Reloading the page clears unsent text. Theme, sidebar size, desktop Workflow visibility and the most recent project identifier are saved in this browser.

## Attention per accepted change

Open Analytics to see the total recorded human minutes divided by accepted tasks. Include active intake, planning, questions, review and rework. Count shared minutes once. The numerator covers all closed attempts, including cancelled and superseded work. Open the corresponding task on Work plan to fill in missing time or correct a value. The dashboard withholds the average until every closed task is timed and at least one was accepted. Unfinished tasks stay out of the calculation.

## Live chat

Your message appears in Discussion immediately. Watch Workflow beside it or use the panel icon on narrow screens. Use Add context or Enter during a local turn to send a text correction. Changes to an already dispatched cloud task need a separate revision. The side panel uses the last observed GitHub task state. Follow the task link for GitHub’s detailed logs. You can switch projects while a local response streams. A refresh closes the stream. The host continues an Auto turn and the workspace polls for the saved response.

Expand View steps under a saved reply for timing and tool outcomes. Plans stay in the conversation with a Review work plan link. History remains readable after reload. Save a decision when a detail must persist beyond the recent messages sent to the model. If the connection breaks, check the saved transcript before retrying. A local stop cannot recall a request already received by the provider.

For an existing project, use Project settings and Browse GitHub repositories to add or remove links. Check the role and optional folder for each before saving. A link is a cloud target and a project reference. No checkout is downloaded automatically.

## Answering questions

When Copilot needs input, choose an answer in Discussion or the project Inbox. A form can have up to five questions. It can offer one choice, checkboxes, Yes or No, a number, a date or text. Other appears when custom answers are allowed. Save each answer as a decision. A form answer resumes its own request. A project-wide saved decision supersedes pending drafts and queued work. A recommendation never approves implementation or an external action.

Open Ask for clarification to request an example or verify a source. Decide later keeps the same ID and pauses that question. The last answer automatically queues the next step for new requests. Older conversations retain their manual continuation button. Attachment bytes apply to the first turn. Restate important constraints as text.

Use Workflow & plans to inspect requirements, linked tasks, evidence, traces and prior revisions. Download a Markdown plan or a YAML context snapshot. Select a section and request a revision to limit the change to one task and its dependents. Use the exact revision link to return to it later.

## Capturing previews

In Discussion, ask Copilot to take a screenshot and include the exact local address, such as `http://localhost:5173/`. Choose Capture desktop or Capture mobile to confirm. The camera button also takes a local URL directly. Use a trusted running app with a port above 1023 and no credentials, query or fragment. The new browser session has no existing logins. Cross-origin assets, redirects, WebSockets and requests other than GET are blocked.

In Work plan, a reviewed or accepted task can capture an approved, standalone HTML file at its recorded commit. The desktop host fetches the file using the project account and renders it offline. Pages requiring other files or a build need a running local preview. Confirm the short commit ID before using an image as evidence. Screenshots cannot satisfy CI.

Click the image in Discussion or Work plan for a full-size view, or use Download PNG. Images stay on this computer. To send a screenshot to a vision-capable model, explicitly attach it to a new message.

## Autonomy

The Autonomy switch is off by default. In Project settings choose Compare recommendations without acting for Shadow. When the switch is on, the Developer Proxy handles allowed questions and reviews plans. Start with Plans and a small call limit. Draft permits paid cloud work. Merge allows reviewed integration. Set an expiry and enable independent review before expecting automatic acceptance. Pause stops new worker steps. Switching off revokes queued proxy approvals. Already-started jobs may continue in GitHub.

In the global Inbox, Needs you lists active questions, interrupted requests and tasks to review. Use Deferred to return to postponed questions, Handled to check saved answers and Improvements for background findings and workflow suggestions. Existing Improvements links still work. Answer there or in the project. Change proxy answer reopens an automatically answered question before planning. Once a plan exists, request a revision on the affected task.

## Tools and background agents

Settings lists local models, skills, plugins and compatible user and workspace MCP sources. Use Configure tools in chat to adjust eligible reads per project and account. A new MCP definition starts only after selection. Test connects and lists advertised tools. Its read-only entries can be turned off individually. Review local programs and sign in through the provider where needed. Web fetch accepts exact HTTPS links in the brief or project knowledge. Local changes and arbitrary shell commands stay outside research sessions.

In Agents, select a completed request and choose Run review. Open Review settings to select the model or enable automatic reviews for future completed requests. A failed review needs an explicit retry. Findings link to the Inbox. Confirm a target in the same account before Apply fix. A workflow defect usually belongs in the Harness project. Inspect the resulting plan and repeat the original failing scenario and a passing control.

While a review runs, Agents shows the saved queue time, elapsed time and observed Copilot activity. When output starts streaming, the counter measures received characters. A dropped viewing connection does not cancel the worker. Reopening Agents restores the current progress or the saved result.

Every new completed review explains the outcome under **Why this result**, lists what was checked and describes limitations. Expand **Review activity and evidence** for review milestones, cited source events and the detailed report when available. Older runs retain their original evidence and may have no assessment. Rerunning creates a separate attempt and may spend Copilot credits.

## Reading a work plan

Use Discussion to request a change. Open Work plan to review each proposed unit of cloud work. A plan version identifies a revision of that task. Advanced → Add task creates an independent draft. The inspector keeps these under Standalone tasks. A completed conversation can still have separate implementation work pending. The independent reviewer gives advice from the diff. Verification depends on the recorded checks, scope and commit.

## Settings and local browser

- Connections lists discovered sources. An enabled server is trusted for the current project. Test starts a temporary session and shows a timestamp, OAuth status where available and advertised tools. Sign in again opens the provider flow for a remote server. Local commands may manage credentials outside Copilot. Edit imported definitions at the source. In Discussion, open **Configure tools** with the wrench and choose **Add server** to manage project-only HTTPS endpoints without credentials or query strings. Saving an edit requires trusting the endpoint again.
- Settings shows a searchable, read-only inventory. Tools shows what Copilot imported and whether chat can use each entry. Workflow-managed tools have an explanation. Skills offers a separate preview. Models identifies restrictions reported by Copilot or Harness. Cloud availability is checked on submission.
- Use the model selector next to your message to choose a model. The wrench is optional. Built-in reads are available by default within the project policy. Tool, server and skill switches in the wrench apply from the next message for this project and account. Viewing Settings preserves saved preferences.
- Start the application under test separately. Open Browser and paste a loopback URL with a port above 1023. Click the preview, use Manual controls or describe a check with exact expected text. Draft check shares the visible page text and control labels with Copilot. Review the steps, then choose Step or Run check. Pause takes effect after the current action. Each action refreshes the image, event list and page snapshot. Use Read page to refresh after asynchronous changes.
- Save screenshot adds the image to Discussion and optionally a task. Discuss result drafts a message for editing. Changing views closes the browser. Use disposable data and review [the network limits](adr/0007-local-verification.md) first.

## Recovery

A saved remote ID is the recovery anchor. A blocked identified task can reconnect without creating another. A running claim with unknown submission status must be inspected on GitHub before any replacement. A request cancelled in the browser cannot guarantee that remote computation stopped. Check the GitHub task before retrying. Use the GitHub task page to stop remote work.
