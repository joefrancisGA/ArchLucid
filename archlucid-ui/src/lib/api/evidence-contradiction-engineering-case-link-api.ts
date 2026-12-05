import { encodeRequiredPathSegment } from "./api-boundary-normalization";
import { apiGetJsonWithTrace } from "./http";

export type EvidenceContradictionEngineeringCaseLinkResponse = {
  readonly reviewCaseId: string | null;
  readonly engineeringImpactsPath: string | null;
};

/** GET retained-pin engineering case link for one scoped contradiction finding (FND-115). */
export async function getEvidenceContradictionEngineeringCaseLink(
  runId: string,
  findingId: string,
): Promise<EvidenceContradictionEngineeringCaseLinkResponse | null> {
  const encodedRunId = encodeRequiredPathSegment(runId, "runId");
  const encodedFindingId = encodeRequiredPathSegment(findingId, "findingId");

  try {
    const { data } = await apiGetJsonWithTrace<EvidenceContradictionEngineeringCaseLinkResponse>(
      `/v1/runs/${encodedRunId}/findings/${encodedFindingId}/evidence-contradiction/engineering-case-link`,
    );
    return data;
  } catch {
    return null;
  }
}

export function evidenceContradictionEngineeringImpactsProxyHref(impactsPath: string): string {
  const trimmed = impactsPath.trim();

  if (!trimmed.startsWith("/v1/")) {
    return trimmed;
  }

  return `/api/proxy${trimmed}`;
}