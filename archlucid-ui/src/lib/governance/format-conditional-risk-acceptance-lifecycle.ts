import type { ConditionalRiskAcceptanceLifecycleView } from "./conditional-risk-acceptance-lifecycle-types";

export function formatConditionalRiskAcceptanceLifecycleExport(
  view: ConditionalRiskAcceptanceLifecycleView,
): string {
  const lines = [
    "Conditional risk acceptance lifecycle (FND-138/139)",
    `Risk exception: ${view.riskExceptionId}`,
    `Finding: ${view.findingId}`,
    `Outcome: ${view.outcome ?? "—"}`,
    `Finding suppressed: ${view.findingSuppressed ? "yes" : "no"}`,
    `Evaluated at (UTC): ${view.evaluatedAtUtc ?? "—"}`,
    "Notice delivery: engineering records intents only; no customer notices from this export.",
    "",
    "Episodes:",
  ];

  if (view.episodes.length === 0) {
    lines.push("  (none)");
    return lines.join("\n");
  }

  for (const episode of view.episodes) {
    lines.push(
      `  - ${episode.episodeId} opened=${episode.openedAtUtc} closed=${episode.closedAtUtc ?? "—"} escalated=${episode.escalatedAtUtc ?? "—"} obligation=${episode.noticeObligation}`,
    );
  }

  return lines.join("\n");
}