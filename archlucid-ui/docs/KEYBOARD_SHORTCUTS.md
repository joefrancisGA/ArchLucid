# ArchLucid architect workspace — keyboard shortcuts

**Audience:** Operators using `archlucid-ui` and developers extending the shell.  
**Tests:** `src/integration/keyboard-shortcuts-*.test.tsx`

## Overview

The shell exposes **fast navigation** and **page actions** via the keyboard. Design choices:

| Principle | Rationale |
|-----------|-----------|
| **Alt + letter / number** | Avoids most browser chrome conflicts (Ctrl/Cmd+N/T/W, copy/paste, etc.). |
| **Input guard** | Shortcuts do not fire while focus is in `<input>`, `<textarea>`, `<select>`, or `contenteditable` (see [`useKeyboardShortcuts`](../src/hooks/useKeyboardShortcuts.ts)). |
| **Progressive discoverability** | Help overlay (**Shift+?**), nav `title` + `aria-keyshortcuts`, command palette (**Ctrl+K**), and footer hint text—operators learn without reading this doc first. |

Global shortcuts register on `window` via [`AppShellSyncKeyboardShortcutListener`](../src/components/shell/AppShellSyncKeyboardShortcutListener.tsx) in [`AppShellClient`](../src/components/AppShellClient.tsx). Alt+letter navigation works from anywhere in the shell, including when focus is on the header or sidebar — you do **not** need to Tab into main content first.

When focus is inside a dialog, shared shell and page shortcuts leave the key to that dialog. Ctrl+K or Cmd+K still closes the command palette from within its own search box. Escape closes the focused surface when it owns the key; search and shell toggles leave composing or already-handled keystrokes alone.

The deferred **Shift+?** help overlay still mounts from [`KeyboardShortcutProvider`](../src/components/KeyboardShortcutProvider.tsx) in [`layout.tsx`](../src/app/layout.tsx); that wrapper does not gate Alt navigation.

## Command palette (Ctrl+K)

| Surface | Behavior | Visible label |
|---------|----------|----------------|
| Header trigger ([`CommandPalette.tsx`](../src/components/CommandPalette.tsx)) | **Ctrl+K** and **⌘K** (macOS `metaKey`) both open/close the palette | Always **`Ctrl+K`** in chips and tooltips — never the ⌘ glyph ([`keyboard-shortcut-display.ts`](../src/lib/keyboard-shortcut-display.ts)) |
| Palette **work** actions (LI-07 / LD-09 / IS-10) | On draft routes: **Save changes**. On review-detail when finalize is ready: **Finalize review**. On review-detail when room elicitation is available: **Start room elicitation**. On review finding inspect with dirty guarded fields: **Save changes**. On workspace settings when cost settings are editable: **Save cost settings**. On findings / review-detail: next / previous / Alt+1–3 dispositions; **Open checklist band** on review-detail. On alerts: next / previous / Alt+1–3 triage. **Undo last reversible change** appears only while a reversible Undo control is on the page — not as a dead Home row. **Compare this review** appears in the This review group when a run id is in scope. | Same labels as [`command-palette-handler-actions.ts`](../src/lib/command-palette-handler-actions.ts) |
| Global search ([`GlobalSearchBar.tsx`](../src/components/GlobalSearchBar.tsx)) | **`/`** focuses the header search input when focus is not in a text field ([`useSearchShortcut`](../src/hooks/useSearchShortcut.ts)) | Not shown as a chip; documented here |
| Sidebar footer | *(removed)* | No duplicate “Search pages” hint in the nav column |

`aria-keyshortcuts` uses `Control+K`; `aria-label` omits the combo so native browser tooltips do not substitute ⌘ on macOS.

## Global shortcuts (`SHORTCUTS`)

| Combo | Action | Navigates to |
|-------|--------|--------------|
| **Alt+N** | Start review / draft editor | `/architecture/architectures/new` (Working); Guided intake wizard at `/architecture/reviews/new` |
| **Alt+R** | Packages list (Guided) / architecture desk or portfolio (Working) | Guided: `/architecture/reviews`; Working: last-open `/architecture/architectures/{id}` or `/architecture/architectures` |
| **Alt+C** | Compare | Guided: `/insights/compare-two-reviews`; Working: nested `/architecture/architectures/{id}/compare` (scopes base run on review-detail) |
| **Alt+A** | Ask (Q&A) | Guided: `/insights/ask-review-questions`; Working: nested `/architecture/architectures/{id}/ask` |
| **Alt+G** | Governance findings | Guided: `/governance/findings`; Working: nested `/architecture/architectures/{id}/findings` |
| **Alt+Y** | Graph | Guided: `/insights/evidence-graph`; Working: nested `/architecture/architectures/{id}/graph` |
| **Alt+L** | Alerts | `/governance/alerts` |
| **Alt+H** | Overview | `/` |
| **Shift+?** | Open / close help (Escape closes) | *(dialog only)* |

Registry: [`src/lib/shortcut-registry.ts`](../src/lib/shortcut-registry.ts) (`SHORTCUTS`). Help dialog also lists **Alerts page** combos from `ALERTS_PAGE_SHORTCUTS`, **Findings page** combos from `FINDINGS_PAGE_SHORTCUTS`, and **Review page** combos from `REVIEW_DETAIL_PAGE_SHORTCUTS`.

## Page-specific: Alerts (`/alerts`)

Focus an alert card (`role="article"`, `tabIndex={0}`, `data-alert-id`) or a control inside it. Implemented in [`useAlertCardShortcuts`](../src/hooks/useAlertCardShortcuts.ts) on [`governance/alerts/page.tsx`](../src/app/%28operator%29/governance/alerts/page.tsx). **Alt+1–3 register only when** the same **`useOperateCapability()`** gate used for triage **Confirm** is true (Execute+ rank in the shell); read-tier callers keep **Alt+J / Alt+K** only.

| Combo | Action |
|-------|--------|
| **Alt+1** | Acknowledge focused alert (Execute+ shell rank) |
| **Alt+2** | Resolve focused alert (Execute+ shell rank) |
| **Alt+3** | Suppress focused alert (Execute+ shell rank) |
| **Alt+J** | Focus next card (wraps from last → first) |
| **Alt+K** | Focus previous card (stays on first) |

At Execute+, shortcuts call the same path as the triage buttons (then **Confirm** applies the write).


## Page-specific: Findings (`/governance/findings` and review findings lists)

On **Working**, architecture-nested findings (`/architecture/architectures/{id}/findings`) is the inhabited afternoon document — not a pipeline Home. **Alt+N** starts nested review work on the open architecture; **Alt+R** returns to the architecture desk (`/architecture/architectures/{id}`). On load, Working nested findings focuses the first `[data-finding-id]` card (or use **Skip to findings list**) so **Alt+1–3** work immediately.

Focus a finding card or row (`data-finding-id`, typically `role="article"` / `tabIndex={0}`) or a control inside it. Implemented in [`useFindingCardShortcuts`](../src/hooks/useFindingCardShortcuts.ts) via [`FindingKeyboardTriageHost`](../src/components/governance/findings/FindingKeyboardTriageHost.tsx). **Alt+1-3 register only when** the same **`useOperateCapability()`** gate used for disposition confirm is true (Execute+ rank in the shell); read-tier callers keep **Alt+J / Alt+K** only. Selected finding persists in the **`focusedFinding`** URL query on refresh (IH-064).

| Shortcut | Action |
|----------|--------|
| **Alt+1** | Accept focused finding (Execute+ shell rank) |
| **Alt+2** | Mark focused finding remediated (Execute+ shell rank) |
| **Alt+3** | Reject focused finding as not applicable (Execute+ shell rank) |
| **Alt+J** | Focus next finding (wraps from last to first) |
| **Alt+K** | Focus previous finding (stays on first) |


## Page-specific: Diagram reconcile (`/governance/infrastructure/diagram-reconcile`, `/infrastructure/diagram-reconcile`)

Implemented in [`DiagramReconcileWorkbenchClient`](../src/app/(operator)/governance/infrastructure/diagram-reconcile/DiagramReconcileWorkbenchClient.tsx) and [`use-diagram-reconcile-workbench-shortcuts`](../src/app/(operator)/governance/infrastructure/diagram-reconcile/use-diagram-reconcile-workbench-shortcuts.ts). **Alt+Shift+R** avoids the browser hard-reload chord (**Ctrl+Shift+R**).

| Combo | Action |
|-------|--------|
| **Ctrl+Enter** | Ingest diagram on sealed review record (opens confirm dialog) |
| **Alt+Shift+R** | Reconcile / compare against selected inventory snapshot |
| **J** | Select next correspondence row |
| **K** | Select previous correspondence row |

## Page-specific: Diagrams (`/governance/infrastructure/diagrams`)

Focus the diagram viewport (`data-testid="architecture-diagram-viewport"`, `tabIndex={0}`) before using zoom shortcuts. The same actions are also labeled buttons above the canvas: **Zoom in**, **Zoom out**, **Reset to 100%**, and **Fit in view**. Implemented in [`ArchitectureDiagramViewer`](../src/components/architecture/ArchitectureDiagramViewer.tsx).

| Combo | Action |
|-------|--------|
| **+** or **=** | Zoom in |
| **−** | Zoom out |
| **0** | Reset to 100% |

Zoom level persists in the `diagZoom` URL query parameter while you stay on the workbench.

## Page-specific: Review detail (`/architecture/reviews/[reviewId]`)

Focus a finding card on the Findings tab (or governance findings lists). **Alt+J/K** and **Alt+1–3** respect the visible classification band in Working mode (IS-07 / IS-10). Implemented via [`FindingKeyboardTriageHost`](../src/components/governance/findings/FindingKeyboardTriageHost.tsx).

| Combo | Action |
|-------|--------|
| **Alt+C** | Compare this review (Working mode only — prefills base run) |
| **Ctrl+Shift+S** | Save architecture draft from the review workbench when the draft editor is open |
| **Alt+J** | Focus next finding in the visible band |
| **Alt+K** | Focus previous finding in the visible band |
| **Alt+1** | Accept focused finding (Execute+ shell rank) |
| **Alt+2** | Mark focused finding remediated (Execute+ shell rank) |
| **Alt+3** | Reject focused finding as not applicable (Execute+ shell rank) |
| **Alt+M** | Toggle room elicitation on a completed review (Working; keeps default layout — no projector zoom) |

Palette **Finalize review**, **Start room elicitation**, **Save changes**, and **Open checklist band** mirror the visible controls on the open review surface (LD-09 / IS-10 / DR-16). **Shift+?** lists desk work shortcuts before navigation when Working mode is active.

## Page-specific: Workspace settings (`/administration/workspace-settings`)

Implemented in [`use-tenant-settings-shortcuts.ts`](../src/app/(operator)/administration/workspace-settings/_sections/use-tenant-settings-shortcuts.ts) on [`TenantSettingsPageClient.tsx`](../src/app/(operator)/administration/workspace-settings/_sections/TenantSettingsPageClient.tsx). **Ctrl+S** saves tenant cost settings when the save control is enabled. The command palette lists **Save cost settings** on the same route when the cost settings form is editable.

| Combo | Action |
|-------|--------|
| **Ctrl+S** | Save tenant cost settings |

## Page-specific: Extract & upload (`/administration/extract-upload`)

Implemented in [`use-extract-upload-shortcuts.ts`](../src/app/(operator)/administration/extract-upload/_sections/use-extract-upload-shortcuts.ts) on [`ExtractUploadSettingsPageClient.tsx`](../src/app/(operator)/administration/extract-upload/_sections/ExtractUploadSettingsPageClient.tsx). The command palette lists **Focus inventory upload** and **Copy quick-start command** on the same route when those controls are visible.

| Combo | Action |
|-------|--------|
| **Ctrl+U** | Focus the inventory upload surface |
| **Ctrl+Shift+C** | Copy the quick-start packager command for the selected cloud provider |

## Page-specific: Remediation patterns (`/governance/remediation-patterns`, `/security/remediation-patterns`)

Implemented in [`use-remediation-patterns-shortcuts.ts`](../src/hooks/use-remediation-patterns-shortcuts.ts) on [`RemediationPatternsClient.tsx`](../src/app/(operator)/governance/remediation-patterns/RemediationPatternsClient.tsx). **Ctrl+Enter** / **⌘Enter** import only when the YAML import panel is open and import is enabled.

| Combo | Action |
|-------|--------|
| **Ctrl+Enter** / **⌘Enter** | Import YAML as Draft (import panel open; valid YAML) |
| **J** | Select next pattern registry row |
| **K** | Select previous pattern registry row |
| **A** | Open approve confirmation when the selected under-review version is approvable |

Focus the pattern registry table (`data-testid="remediation-pattern-registry-table-nav"`) before **J** / **K** row navigation.

## Page-specific: Remediation factory (`/governance/remediation-factory`, `/security/remediation-factory`)

Implemented in [`useRemediationFactoryShortcuts.ts`](../src/hooks/useRemediationFactoryShortcuts.ts) on [`RemediationFactoryClient.tsx`](../src/app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx). The command palette lists row navigation, inspect focus, and score explanation on the same routes.

| Combo | Action |
|-------|--------|
| **Alt+J** | Select next row in the priority queue or ranked paths table |
| **Alt+K** | Select previous row |
| **Alt+I** | Focus the path inspect panel |
| **Alt+E** | Explain the selected finding score (simulator) |

## Discoverability

1. **Shift+?** — Full table in the Radix/shadcn dialog ([`KeyboardShortcutProvider`](../src/components/KeyboardShortcutProvider.tsx)).
2. **Shell nav** — [`SidebarNav.tsx`](../src/components/SidebarNav.tsx): extended `title` text includes `(Alt+…)`; `aria-keyshortcuts` matches [`registryKeyToAriaKeyShortcuts`](../src/lib/shortcut-registry.ts). No inline `<kbd>` in the nav (compact layout).
3. **`<ShortcutHint>`** — [`ShortcutHint.tsx`](../src/components/ShortcutHint.tsx): optional visible `kbd` chip for glossary/reference surfaces; **not** used on primary page-header CTAs (nav tooltips + **Shift+?** carry discoverability).
4. **Footer** — Shell hint: “Press Shift+? for keyboard shortcuts.” Alerts page: operator line lists Alt+1–3; read-tier line documents J/K only plus when Alt+1–3 register (`enterprise-controls-context-copy` / page).

## Technical architecture (developers)

**`useKeyboardShortcuts(map)`** ([`useKeyboardShortcuts.ts`](../src/hooks/useKeyboardShortcuts.ts)) — Registers one `window` `keydown` listener; map keys are combo strings (`alt+n`, `shift+?`). Each entry: `{ handler, description, allowInInput? }`. Parses combos with `parseKeyCombo`; skips handlers when `isEditableTarget(event.target)` unless `allowInInput`.

**Global wiring** — `useShortcutNavigation` builds a map from `SHORTCUTS` → `router.push(route)` plus optional `onHelpRequested` for Shift+?. Used inside `KeyboardShortcutProvider` only.

**Add a global shortcut**

1. Add an entry to `SHORTCUTS` in [`shortcut-registry.ts`](../src/lib/shortcut-registry.ts) (`key`, `label`, `description`, `route` or help-only).
2. If it navigates, `useShortcutNavigation` already binds any entry with `route`; no change unless you need custom behavior.
3. Update [`SidebarNav.tsx`](../src/components/SidebarNav.tsx) if the destination has a nav link (title + `aria-keyshortcuts`).
4. Extend [`KeyboardShortcutProvider`](../src/components/KeyboardShortcutProvider.tsx) / registry if the help dialog should show a new section.
5. Add or extend [`src/integration/keyboard-shortcuts-global.test.tsx`](../src/integration/keyboard-shortcuts-global.test.tsx).

**Add page-specific shortcuts**

1. Add `PAGE_SHORTCUTS` or extend `ALERTS_PAGE_SHORTCUTS`-style lists in [`shortcut-registry.ts`](../src/lib/shortcut-registry.ts) for documentation.
2. Create `useYourPageShortcuts({ ... })` calling `useKeyboardShortcuts` with a focused-element strategy (see [`useAlertCardShortcuts.ts`](../src/hooks/useAlertCardShortcuts.ts)).
3. Mount the hook from the page client component.
4. Add integration tests alongside [`keyboard-shortcuts-alerts.test.tsx`](../src/integration/keyboard-shortcuts-alerts.test.tsx) / [`keyboard-shortcuts-findings.test.tsx`](../src/integration/keyboard-shortcuts-findings.test.tsx).

**Skip link** — “Skip to main content” targets `#main-content` inside `KeyboardShortcutProvider`; shortcuts apply after focus lands in main.

## Accessibility

- **`aria-keyshortcuts`** on shell nav links matches registry combos (e.g. `Alt+N`). Exposes shortcuts to supporting AT; primary instructions remain titles and the help dialog.
- **Dialog** — Radix Dialog provides focus trap, `DialogTitle` / `DialogDescription`, visible close control, Escape to dismiss.
- **WCAG 2.1.4 Character Key Shortcuts** — No bare single-letter shortcuts: every shortcut requires **Alt**, **Shift** (for `?`), or **Alt+digit** / **Alt+J/K** on Alerts. Users are not forced to use single printable keys alone.

## Page-specific: Audit evidence lineage lookup (`/governance/audit-evidence`, `/compliance/audit-evidence`)

Implemented in [`AuditEvidenceLookupClient`](../src/app/(operator)/governance/audit-evidence/AuditEvidenceLookupClient.tsx).

| Combo | Action |
|-------|--------|
| **Enter** (in Lineage Link field) | Apply pasted lineage URL to identifier fields |
| **Enter** (with valid identifiers) | Open evidence lineage |
| **Ctrl+Enter** | Open evidence lineage when identifiers are valid (no-op while primary is disabled) |

## Component wiring

```mermaid
flowchart TB
  subgraph root["Root layout"]
    L["layout.tsx"]
    KSP["KeyboardShortcutProvider"]
    L --> KSP
  end
  KSP --> USN["useShortcutNavigation"]
  USN --> UKS1["useKeyboardShortcuts"]
  USN --> R["next/router push"]
  KSP --> HD["Help Dialog\nShift+?"]
  subgraph alerts["Alerts page"]
    AP["governance/alerts/page.tsx"]
    UAC["useAlertCardShortcuts"]
    AP --> UAC
    UAC --> UKS2["useKeyboardShortcuts"]
  end
```

## See also

- [OPERATOR_SHELL_TUTORIAL.md](./OPERATOR_SHELL_TUTORIAL.md) — Next.js / shell orientation.
- Repo onboarding: [CANONICAL_FIRST_RUN_PATH.md#first-architecture-review-walkthrough](../../docs/library/CANONICAL_FIRST_RUN_PATH.md#first-architecture-review-walkthrough) — getting oriented in the wider codebase.

## Local development only

These shortcuts are active only when `NODE_ENV=development` (for example `npm run dev`). They are not registered in production bundles.

| Combo | Action |
|-------|--------|
| **Alt+Shift+D** | Cycle shell density override (`buyer-polished` → `full-operator` → build default) and reload |
| **Ctrl+Shift+H** | Hide or show the home-page **Dev testing quick switch** panel (persists in `localStorage`) |

The quick-switch panel also exposes shell-density and dev-role override buttons on the workspace overview (`/`). **Internal Operations** appears in the sidebar when the full architect workspace is active (`NEXT_PUBLIC_OPERATOR_EXPERIENCE=operator` in `archlucid-ui/.env.development`, or choose **Full operator** in the quick-switch panel).
