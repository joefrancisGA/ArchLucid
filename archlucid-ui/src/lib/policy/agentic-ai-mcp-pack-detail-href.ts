import { POLICY_PACKS_REVIEW_ID_QUERY_PARAM } from "@/lib/policy-packs-review-handoff";

export function buildAgenticAiMcpPackDetailHref(
  policyPackId: string,
  scopedReviewId?: string | null,
): string {
  const packKey = policyPackId.trim();
  const reviewId = scopedReviewId?.trim() ?? "";

  if (packKey.length === 0)
    return "/governance/policy-packs";

  const params = new URLSearchParams();

  if (reviewId.length > 0)
    params.set(POLICY_PACKS_REVIEW_ID_QUERY_PARAM, reviewId);

  const query = params.toString();

  return `/governance/policy-packs/${encodeURIComponent(packKey)}${query.length > 0 ? `?${query}` : ""}`;
}