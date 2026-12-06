# A simpler Harness workspace

Design proposal · December 2026

A developer opening a project should be able to tell what is running, what needs a decision and where to inspect the evidence within a few seconds. Keep the Tenaska wordmark, burgundy accents and familiar navigation. Give the conversation most of the space.

## Project view

```text
┌──────────────────┬───────────────────────────────────────┬────────────────────────┐
│ Tenaska  Harness │ Operations  /  Shift reports          │ Workflow            ×  │
│                  │                                       │                        │
│ Home             │ You                                   │ 2 of 4 tasks complete  │
│ Inbox         2  │ Add export to the weekly summary.     │                        │
│ Agents           │                                       │ ✓ Read requirements    │
│ Activity         │ Copilot                               │ ✓ Plan export          │
│ Analytics        │ I found two supported formats.        │ ● Choose format        │
│                  │                                       │ ○ Implement export     │
│ Projects         │ Which format should we use?           │                        │
│   Shift reports  │ Recommended • CSV works in Excel.     │ View plan · v2         │
│   Dispatch       │ (•) CSV   ( ) PDF    ( ) Other        │ Changed files          │
│                  │ [Save decision]   Explain             │ Checks and evidence    │
│                  │                                       │                        │
│                  │ Add context…                          │                        │
│ Settings         │ Attach   Tools   Haiku   Autonomy  ↑  │                        │
└──────────────────┴───────────────────────────────────────┴────────────────────────┘
```

Illustrative content only. Every operational label in the application must come from persisted state or an observed event. Use a stable navigation rail, flexible reading column and optional inspector, following the division of content in [GitHub Primer PageLayout](https://primer.style/product/components/page-layout/).

## Visual system

| Element | Proposed treatment |
| --- | --- |
| Type | Keep Nunito Sans for 15 px conversation text, 14 px controls and 13 px metadata. Reserve Barlow Semi Condensed for the 26 px page title. Use weight and spacing for section headings. |
| Color | Warm gray workspace, white work surface, near-black text. Use burgundy for one main action, active navigation and focus. Use text and icon together for status. Dark mode uses the same roles with adjusted contrast. |
| Spacing | Use 4, 8, 12, 16, 24 and 32 px. Keep 8 px between related actions, 16 px within a section and 24 px between sections. |
| Surfaces | One continuous conversation. Use separators for lists. Reserve bordered surfaces for decisions, documents and dialogs. Use a 6 px corner radius and shadows only for overlays. |
| Controls | Keep icons paired with visible text for unfamiliar actions. Target 40 px desktop and 44 px touch controls. Keep an obvious keyboard focus indicator. |
| Feedback | Show a quiet loading placeholder where content will appear. Keep the previous successful view during refresh. Show errors inline with a recovery action. Respect reduced motion. |

The spacing and type proposals adapt [Fluent 2 layout](https://fluent2.microsoft.design/layout) and [typography](https://fluent2.microsoft.design/typography). Reserve placeholder space only for dynamic content, as recommended in [Fluent loading guidance](https://fluent2.microsoft.design/components/web/react/core/skeleton/usage).

## Screen changes

| Area | First thing visible | On demand |
| --- | --- | --- |
| Home | Resume the last project, decisions waiting, active work | Historical metrics and project management |
| Chat | Current conversation, question forms, compact composer | Tool details and older interruptions |
| Workflow | Current task, blockers, progress and next action | Dependencies, file changes, plan versions, screenshots and checks |
| Inbox | One cross-project list grouped by needs you, deferred and handled | Filters, proxy context and finding details |
| Agents | Current review, recent outcomes and evidence links | Model preferences, automatic review settings and past attempts |
| Activity and Analytics | Active work, attention per accepted change and coverage of timing data | Historical runs, filters and timing corrections |
| Settings | Account status and project selector | Searchable tools grouped by provider, connection checks, skills and sign-in help |

Move the standalone Improvements list into an Inbox filter after preserving its existing links. Keep the Agents page as the home of review history. This reduces the number of places that compete for attention.

## Responsive behavior and acceptance

- At 1200 px and above, show the rail and an optional 320–380 px inspector. Cap the chat reading measure near 75 characters per line.
- At intermediate widths, collapse navigation first. Open plans in a dismissible side panel when the remaining chat column would be too narrow.
- On phones, show one view at a time. Use a full-height sheet for workflow, tools and files. Keep the active answer and submit action reachable above the software keyboard. Restore scroll position and focus when returning.
- Check 320, 390, 768, 1024 and 1440 CSS pixels, large text, 400% browser zoom, both themes, long repository names, keyboard navigation and slow or failed loads. Follow [W3C reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) and [status message guidance](https://www.w3.org/WAI/WCAG22/Understanding/status-messages.html). Announce meaningful stage changes without announcing each character received.

## Rollout

1. Introduce shared theme variables and reusable field, action, status, list and loading components. Scope shell styling to its own elements. Capture representative visual tests.
2. Pilot the chat, question form and inspector together. Compare finding a blocked task, answering it and checking its plan against the current build.
3. Apply the same components to Inbox, Agents, Settings and the remaining screens. Preserve existing routes and compare active human minutes per accepted change, time to first decision, missed blockers and unnecessary clicks before replacing the old layouts.
