import {
  SECURITY_EVIDENCE_PATH_RANK_AUTHORITY_WITHHOLD_READER,
  shouldSuppressAuthoritativeExposureClaims,
} from "@/lib/security-evidence-path-authority-display";
import {
  formatSecurityEvidencePathRankReaderSentence,
  type SecurityEvidencePathRankReaderInput,
} from "@/lib/security-evidence-path-rank-reader-sentence";
import type { AttackerSecurityStatePathAuthority } from "@/lib/security-evidence-path-types";

export function formatSecurityEvidencePathRankReaderSurfaceSentence(
  rank: SecurityEvidencePathRankReaderInput,
  authority: AttackerSecurityStatePathAuthority | null | undefined,
): string {
  if (shouldSuppressAuthoritativeExposureClaims(authority)) {
    return SECURITY_EVIDENCE_PATH_RANK_AUTHORITY_WITHHOLD_READER;
  }

  return formatSecurityEvidencePathRankReaderSentence(rank);
}