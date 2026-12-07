# A simpler Harness workspace

Workspace design guide · December 2026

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

| Element | Treatment |
| --- | --- |
| Type | Keep Nunito Sans for 15 px conversation text, 14 px controls and 13 px metadata. Reserve Barlow Semi Condensed for the 26–29 px page title. Use weight and spacing for section headings. |
| Color | Light gray sidebar, white work surface, near-black text. Use burgundy for one main action, active navigation and focus. Use text and icon together for status. Dark mode uses the same roles with adjusted contrast. |
| Spacing | Use 4, 8, 12, 16, 24 and 32 px. Keep 8 px between related actions, 16 px within a section and 24 px between sections. |
| Surfaces | One continuous conversation. Use separators for lists. Reserve bordered surfaces for decisions, documents and dialogs. Use 8 px corners on controls, 12 px on panels and a light shadow on the composer and overlays. |
| Controls | Keep icons paired with visible text for unfamiliar actions. Use compact desktop controls and expand primary actions to at least 42 px on phones. Keep an obvious keyboard focus indicator. |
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
| Settings | Account status and project selector | Searchable inventory, skill previews, models, connection checks and sign-in help. Use the Discussion wrench to change selections. |

Inbox groups improvements with other items awaiting attention. Old `#Improvements` links open that filter. `#Inbox/<finding-id>` opens the same view at the cited finding. Agents remains the home of review history.

## Responsive behavior and acceptance

- Above 1140 px, Workflow shares the project view in a 300–360 px column. The user can hide it. Keep conversation text close to 79 characters per line.
- At 1140 px and below, open Workflow in a dismissible sheet. At 880 px and below, move the sidebar into the Menu drawer. The desktop sidebar and Workflow preferences survive these changes.
- On phones, tools and the project inspector use full-height dialogs. Keep answer and submit actions reachable. Check focus restoration when closing a dialog.
- Check 320, 390, 768, 1024 and 1440 CSS pixels, large text, 400% browser zoom, both themes, long repository names, keyboard navigation and slow or failed loads. Follow [W3C reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) and [status message guidance](https://www.w3.org/WAI/WCAG22/Understanding/status-messages.html). Announce meaningful stage changes without announcing each character received.

## Maintenance and checks

Shared color, typography and control rules live in [theme.css](../client/src/layout/theme.css). Keep navigation in [layout](../client/src/layout/Navigation.tsx), overview lists in [overview.css](../client/src/overview/overview.css) and chat layout in [conversation.css](../client/src/delivery/conversation.css). Scope layout rules to the owning component. Global header and input sizing can distort tool rows inside dialogs.

The [navigation tests](../client/tests/workspace-navigation.spec.ts) exercise saved preferences, unsent text, drawer focus, old links and both themes at five widths. The [inspector tests](../client/tests/workspace-inspector.spec.ts) measure the space available to read an activity entry. Use the [verification matrix](testing.md) and check with long names and multiple active projects. The change in time to first decision and human minutes per accepted change still needs evaluation with users.
