import {
  isInsufficientEvidencePathConfidenceBand,
  isSecurityEvidencePathConfidenceBandAbsent,
  securityEvidencePathKindCode,
} from "@/lib/security-evidence-path-presentation";
import type { SecurityEvidencePathRankSummary } from "@/lib/security-evidence-path-types";

export const REMEDIATION_FACTORY_PATH_VIEW_VALUES = [
  "all",
  "public-exposure",
  "privilege",
  "insufficient-evidence",
] as const;

export type RemediationFactoryPathView = (typeof REMEDIATION_FACTORY_PATH_VIEW_VALUES)[number];

export function resolveRemediationFactoryPathViewForRankedPath(
  row: Pick<SecurityEvidencePathRankSummary, "pathKind" | "pathConfidenceBand">,
): RemediationFactoryPathView {
  if (isInsufficientEvidencePathConfidenceBand(row.pathConfidenceBand)) {
    return "insufficient-evidence";
  }

  if (isSecurityEvidencePathConfidenceBandAbsent(row.pathConfidenceBand)) {
    return "all";
  }

  const pathKindCode = securityEvidencePathKindCode(row.pathKind).toLowerCase();

  if (pathKindCode === "intendedreachability") {
    return "public-exposure";
  }

  if (pathKindCode === "privilege") {
    return "privilege";
  }

  return "all";
}

export function remediationFactoryPathViewLabel(view: RemediationFactoryPathView): string {
  switch (view) {
    case "public-exposure":
      return "Public exposure";
    case "privilege":
      return "Privilege paths";
    case "insufficient-evidence":
      return "Insufficient evidence";
    case "all":
      return "All paths";
    default: {
      const _exhaustive: never = view;

      return _exhaustive;
    }
  }
}

export function remediationFactorySelectedPathViewLine(
  viewLabel: string,
  selectedPathIsListed: boolean,
): string {
  if (selectedPathIsListed) {
    return `Path view: ${viewLabel} (matches selected path).`;
  }

  // The collapsed line is shown after a path is chosen. That path may be outside the list.
  return `Path view: ${viewLabel}. The selected path is not in the list below.`;
}
