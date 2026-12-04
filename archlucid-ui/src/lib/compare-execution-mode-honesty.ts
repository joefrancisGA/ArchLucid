import type { RunSummary } from "@/types/authority";
import {
  normalizeStructuralExecutionModeWire,
  StructuralExecutionModeWire,
  type StructuralExecutionModeInput,
  type StructuralExecutionModeWireValue,
} from "@/lib/structural-execution-mode";

export type CompareExecutionModeHonesty = {
  baselineMode: StructuralExecutionModeInput;
  updatedMode: StructuralExecutionModeInput;
  modesDiffer: boolean;
  anyNonReal: boolean;
  advisoryParagraph: string | null;
  modeUnavailable: boolean;
};

const MODE_UNAVAILABLE_ADVISORY =
  "Execution mode metadata was not available for one or both reviews — treat finding and cost deltas as directional only.";

function isNonRealMode(mode: StructuralExecutionModeWireValue | null): boolean {
  return mode !== null && mode !== StructuralExecutionModeWire.Real;
}

/** TB-2071: execution-mode + trust honesty for compare delta narratives. */
export function resolveCompareExecutionModeHonesty(
  baseline: RunSummary | null,
  updated: RunSummary | null,
): CompareExecutionModeHonesty | null {
  if (baseline === null && updated === null) {
    return null;
  }

  const baselineMode = baseline?.structuralExecutionMode;
  const updatedMode = updated?.structuralExecutionMode;
  const baselineLabel = normalizeStructuralExecutionModeWire(baselineMode);
  const updatedLabel = normalizeStructuralExecutionModeWire(updatedMode);
  const modeUnavailable = baselineLabel === null || updatedLabel === null;
  const modesDiffer = !modeUnavailable && baselineLabel !== updatedLabel;
  const anyNonReal = isNonRealMode(baselineLabel) || isNonRealMode(updatedLabel);
  const advisoryParagraph = buildAdvisoryParagraph(baselineLabel, updatedLabel, modesDiffer, anyNonReal);

  return {
    baselineMode,
    updatedMode,
    modesDiffer,
    anyNonReal,
    advisoryParagraph,
    modeUnavailable,
  };
}

function buildAdvisoryParagraph(
  baselineLabel: StructuralExecutionModeWireValue | null,
  updatedLabel: StructuralExecutionModeWireValue | null,
  modesDiffer: boolean,
  anyNonReal: boolean,
): string | null {
  if (baselineLabel === null || updatedLabel === null) {
    return MODE_UNAVAILABLE_ADVISORY;
  }

  if (!modesDiffer && !anyNonReal) {
    return null;
  }

  const lines: string[] = [];

  if (modesDiffer) {
    lines.push(
      `Baseline review used ${baselineLabel} execution and updated used ${updatedLabel} execution — finding and cost deltas may not be directly comparable.`,
    );
  } else if (anyNonReal) {
    lines.push(
      `Both reviews used ${baselineLabel} execution — treat finding deltas as directional only and confirm per-finding trust labels on inspect or export before sponsor sign-off.`,
    );
  }

  lines.push(
    "Compare tables and AI narratives summarize posture shifts; per-finding trust labels on inspect, run detail, and export paths remain authoritative for provenance.",
  );

  return lines.join(" ");
}
