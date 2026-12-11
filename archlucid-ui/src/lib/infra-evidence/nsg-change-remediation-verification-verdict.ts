export type NsgRemediationVerificationClaimStatus = "unknown" | "verified" | "notVerified";

export type NsgChangeRemediationVerificationVerdict = {
  ruleReadback: NsgRemediationVerificationClaimStatus;
  newConnectionsBlocked: NsgRemediationVerificationClaimStatus;
  sessionContainment: NsgRemediationVerificationClaimStatus;
  configurationVerifiedOnly: boolean;
  summaryLines: string[];
  missingEvidenceFollowUps: string[];
};

type JsonVerdict = {
  ruleReadback?: string;
  newConnectionsBlocked?: string;
  sessionContainment?: string;
  configurationVerifiedOnly?: boolean;
  summaryLines?: string[];
  missingEvidenceFollowUps?: string[];
};

const CLAIM_MAP: Record<string, NsgRemediationVerificationClaimStatus> = {
  Unknown: "unknown",
  Verified: "verified",
  NotVerified: "notVerified",
};

export function parseNsgChangeRemediationVerificationVerdict(
  verificationResultJson: string | null | undefined,
): NsgChangeRemediationVerificationVerdict | null {
  if (!verificationResultJson?.trim()) return null;

  try {
    const root = JSON.parse(verificationResultJson) as {
      nsgChangeRemediationVerification?: JsonVerdict;
    };
    const raw = root.nsgChangeRemediationVerification;
    if (!raw) return null;

    return {
      ruleReadback: CLAIM_MAP[raw.ruleReadback ?? "Unknown"] ?? "unknown",
      newConnectionsBlocked: CLAIM_MAP[raw.newConnectionsBlocked ?? "Unknown"] ?? "unknown",
      sessionContainment: CLAIM_MAP[raw.sessionContainment ?? "Unknown"] ?? "unknown",
      configurationVerifiedOnly: raw.configurationVerifiedOnly === true,
      summaryLines: Array.isArray(raw.summaryLines) ? raw.summaryLines.map(String) : [],
      missingEvidenceFollowUps: Array.isArray(raw.missingEvidenceFollowUps)
        ? raw.missingEvidenceFollowUps.map(String)
        : [],
    };
  } catch {
    return null;
  }
}

export function formatNsgRemediationVerificationHeadline(
  verdict: NsgChangeRemediationVerificationVerdict,
): string {
  if (verdict.configurationVerifiedOnly) {
    return "Configuration verified only. Neither new-connection blocking nor session containment is verified.";
  }

  if (
    verdict.newConnectionsBlocked === "verified" &&
    verdict.sessionContainment === "notVerified"
  ) {
    return "New connections blocked on the tested path. In-scope sessions may still be active.";
  }

  if (verdict.sessionContainment === "verified") {
    return "Rule readback, new-connection blocking, and session containment are verified for the declared scope.";
  }

  return verdict.summaryLines[0] ?? "NSG change verification is incomplete for one or more axes.";
}