export const POLICY_PACK_COVERAGE_PROOF_ITEM_ID = "policy-pack-coverage-proof" as const;

const UNPROVEN_RULES_MARKER = " Unproven rules: ";

export type PolicyPackCoverageProofDetailParts = {
  readonly headline: string;
  readonly unprovenRuleSummaries: readonly string[];
};

/** Splits server-built AI-06 coverage proof detail into headline + rule bullets. */
export function parsePolicyPackCoverageProofDetail(
  detail: string | null | undefined,
): PolicyPackCoverageProofDetailParts | null {
  if (!detail?.trim())
    return null;

  const markerIndex = detail.indexOf(UNPROVEN_RULES_MARKER);

  if (markerIndex < 0) {
    return { headline: detail.trim(), unprovenRuleSummaries: [] };
  }

  const headline = detail.slice(0, markerIndex).trim();
  const rulesSegment = detail.slice(markerIndex + UNPROVEN_RULES_MARKER.length).trim();

  if (rulesSegment.length === 0)
    return { headline, unprovenRuleSummaries: [] };

  const withoutTrailingPeriod = rulesSegment.endsWith(".")
    ? rulesSegment.slice(0, -1)
    : rulesSegment;

  const unprovenRuleSummaries = withoutTrailingPeriod
    .split(";")
    .map((segment) => segment.trim())
    .filter((segment) => segment.length > 0);

  return { headline, unprovenRuleSummaries };
}