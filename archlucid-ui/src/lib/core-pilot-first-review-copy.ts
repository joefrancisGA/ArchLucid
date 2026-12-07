import { CLOUD_NEUTRAL_PRIMARY_COPY } from "@/lib/cloud-neutral-primary-copy";

/**
 * Buyer-first labels for the Core Pilot checklist (“architecture review” in operator chrome).
 */
export const CORE_PILOT_FIRST_REVIEW_HEADING = "Create an architecture review";

export const CORE_PILOT_FIRST_REVIEW_HEADING_COMPACT = "First review checklist";

export const CORE_PILOT_FIRST_REVIEW_MINIMIZED_BUTTON = "Show first review checklist";

/** Right-rail heading when a run exists — shortcuts into the curated sample review. */
export const OPERATOR_SAMPLE_PACKAGE_SHORTCUTS_HEADING = "Sample review shortcuts";

/** High-level flow; technical terms (manifest, run ID) stay in step bodies and tooltips. */
export const CORE_PILOT_WORKFLOW_SUMMARY_LINE =
  "Attach evidence → Open the inventory diagram → Read findings → Ask one question → Export the sponsor briefing";

/**
 * One-line next action when the first-review spine has no open gate — keeps buyers on export, not chrome.
 */
export const CORE_PILOT_SPINE_CLEAR_NEXT_ACTION =
  "Next: open Deliverables & exports on this review and download the sponsor briefing (Markdown or DOCX).";

/**
 * Four plain steps for default first-session copy (no manifest / Operate jargon). Shown in collapsed diagnostics on Home
 * and aligned with {@link CORE_PILOT_WORKFLOW_SUMMARY_LINE}.
 */
export const CORE_PILOT_FIRST_SESSION_GUIDANCE_BULLETS: readonly string[] = [
  "Start from New architecture review or the sample showcase — capture goals, constraints, and what you want reviewed.",
  "Let the assessment finish on review detail before you finalize the architecture review — an empty findings list is not a finished package.",
  CLOUD_NEUTRAL_PRIMARY_COPY.corePilotFirstSessionInventoryBullet,
  "Ask one question from Ask review questions, then export the sponsor briefing and audit CSV from Deliverables & exports.",
  "Label Simulator vs Real before you forward any dollar figure — Simulator ROI is illustrative only.",
];

/**
 * Progressive disclosure: advanced surfaces stay available in the shell but are not part of the default four-step path.
 */
export const CORE_PILOT_ADVANCED_TOOLS_DEFERRAL_NOTE =
  "Compare, Replay, Graph, extended approval workflow, alerts, and policy packs stay in the sidebar under Show more — use them after your first finalized review, not as prerequisites.";

/** @deprecated Prefer {@link CORE_PILOT_FIRST_SESSION_GUIDANCE_BULLETS} in UI lists. */
export const CORE_PILOT_FIRST_SESSION_GUIDANCE = CORE_PILOT_FIRST_SESSION_GUIDANCE_BULLETS.join(" ");
