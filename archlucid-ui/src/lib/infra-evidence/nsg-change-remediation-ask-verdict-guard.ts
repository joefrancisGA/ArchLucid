import type { NsgChangeRemediationVerificationVerdict } from "@/lib/infra-evidence/nsg-change-remediation-verification-verdict";

/** Ask may explain the authoritative verdict but must not strengthen claims. */
export function askExplanationWouldUpgradeNsgVerdict(
  authoritative: NsgChangeRemediationVerificationVerdict,
  explanationClaimsSessionContainmentVerified: boolean,
  explanationClaimsNewConnectionsBlocked: boolean,
): boolean {
  if (
    explanationClaimsSessionContainmentVerified &&
    authoritative.sessionContainment !== "verified"
  ) {
    return true;
  }

  if (
    explanationClaimsNewConnectionsBlocked &&
    authoritative.newConnectionsBlocked !== "verified"
  ) {
    return true;
  }

  if (
    explanationClaimsSessionContainmentVerified &&
    authoritative.configurationVerifiedOnly
  ) {
    return true;
  }

  return false;
}