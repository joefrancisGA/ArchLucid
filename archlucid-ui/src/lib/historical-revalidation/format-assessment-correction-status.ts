import type { AssessmentCorrectionStatusView } from "./assessment-correction-status-types";
import { assessmentCorrectionDisplayStateLabel } from "./assessment-correction-status-labels";

/** Plain-text export for sealed-record and governance surfaces (FND-110). Does not authorize notices (FND-111). */
export function formatAssessmentCorrectionStatusExport(
  descriptorSha256: string,
  view: AssessmentCorrectionStatusView,
): string {
  const lines = [
    "Assessment correction status (read-only)",
    "This export does not send customer notices or establish regulatory obligations.",
    "",
    `Original assessment: ${view.originalAssessmentId}`,
    `Pinned descriptor SHA-256: ${descriptorSha256}`,
    `Display state: ${assessmentCorrectionDisplayStateLabel(view.state)}`,
  ];

  if (view.authoritativeAssessmentId !== null) {
    lines.push(`Authoritative assessment reference: ${view.authoritativeAssessmentId}`);
  }

  if (view.history.length === 0) {
    lines.push("", "No supersession rows are recorded for this descriptor pin.");
  } else {
    lines.push("", "Append-only supersession history (newest last):");

    for (const row of view.history) {
      lines.push(
        `- ${row.recordedAtUtc}: ${row.investigationState} · corrected ${row.correctedAssessmentId} · actor ${row.actorPrincipalId}`,
      );
    }
  }

  lines.push(
    "",
    "Investigation pending is not confirmed invalidity. Material customer notices require separate authorized delivery.",
  );

  return `${lines.join("\n")}\n`;
}