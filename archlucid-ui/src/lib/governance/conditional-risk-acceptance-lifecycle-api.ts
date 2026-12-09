import { apiGet } from "@/lib/api/http";
import { governanceStickinessBase } from "@/lib/api/governance-stickiness-api";

import type { ConditionalRiskAcceptanceLifecycleView } from "./conditional-risk-acceptance-lifecycle-types";

export async function fetchConditionalRiskAcceptanceLifecycle(
  riskExceptionId: string,
  findingId: string,
): Promise<ConditionalRiskAcceptanceLifecycleView> {
  const params = new URLSearchParams({ findingId });
  const path =
    `${governanceStickinessBase()}/risk-exceptions/${encodeURIComponent(riskExceptionId)}/conditional-lifecycle?${params.toString()}`;

  return apiGet<ConditionalRiskAcceptanceLifecycleView>(path);
}