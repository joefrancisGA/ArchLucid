import type { PublicIpAssessmentItem } from "./public-ip-assessment-api";

export function buildPublicIpAssessmentSummaryLead(item: PublicIpAssessmentItem | undefined): string | null {
  const address = item?.ipAddress?.trim();

  if (item === undefined || address === undefined || address.length === 0) {
    return null;
  }

  const hasInboundDeny = item.evidence.some(
    (entry) => entry.kind === "inboundDenyRulePresent" && entry.provenance === "ObservedFact",
  );

  if (hasInboundDeny) {
    return `Address ${address} has a recorded inbound deny rule in inventory; live reachability was not tested.`;
  }

  return `Address ${address} is recorded in this capture; live reachability was not tested.`;
}