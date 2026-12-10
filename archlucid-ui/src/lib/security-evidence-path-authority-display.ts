import type { AttackerSecurityStatePathAuthority } from "@/lib/security-evidence-path-types";

export const SECURITY_EVIDENCE_PATH_RANK_AUTHORITY_WITHHOLD_READER =
  "Stored rank scores are prioritization only. State-aware feasibility has not confirmed exploitable exposure for this path." as const;

export const SECURITY_EVIDENCE_PATH_AUTHORITY_WITHHOLD_NOTICE =
  "Do not treat hop confidence, weakest-hop band, or rank dimension prose as confirmed exposure until state-aware feasibility is model-supported with a complete search." as const;

export function mapAttackerSecurityStatePathAuthority(
  raw: Record<string, unknown> | null | undefined,
): AttackerSecurityStatePathAuthority | null {
  if (raw == null) {
    return null;
  }

  return {
    authorizesExecution: raw.authorizesExecution === true,
    contractVersion: typeof raw.contractVersion === "number" ? raw.contractVersion : null,
    pathFeasibilityStatus: typeof raw.pathFeasibilityStatus === "string" ? raw.pathFeasibilityStatus.trim() : "",
    reasonCode: typeof raw.reasonCode === "string" ? raw.reasonCode.trim() : "",
    reportingGate: typeof raw.reportingGate === "string" ? raw.reportingGate.trim() : "",
    searchComplete: raw.searchComplete === true,
    suppressAuthoritativeExposureClaims: raw.suppressAuthoritativeExposureClaims === true,
  };
}

export function shouldSuppressAuthoritativeExposureClaims(
  authority: AttackerSecurityStatePathAuthority | null | undefined,
): boolean {
  return authority?.suppressAuthoritativeExposureClaims === true;
}