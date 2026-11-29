import type { PublicIpAssessmentItem } from "./public-ip-assessment-api";

export function publicIpAssessmentJustification(
  item: PublicIpAssessmentItem,
  hasCaptureGaps: boolean,
): readonly string[] {
  const explanation: string[] = [];
  const observedKinds = new Set(
    item.evidence.filter((entry) => entry.provenance === "ObservedFact").map((entry) => entry.kind),
  );
  const attached = item.attachmentStatus === "attached" && item.attachedResourceId !== null;

  if (attached) {
    explanation.push("The inventory records a direct attachment between this public IP resource and the attached resource cited in the evidence.");
    if (item.intendedReachability === "restrictiveControlPresent"
        && observedKinds.has("publicNetworkAccessDisabled")) {
      explanation.push("Public network access is recorded as disabled on the attachment target. This configuration is a recorded restriction, but its effect on this IP's traffic has not been verified.");
    }
    if (item.intendedReachability === "restrictiveControlPresent"
        && observedKinds.has("inboundDenyRulePresent")) {
      explanation.push("The inventory records an inbound deny rule on a network security group associated with the attachment. The assessment does not establish whether that rule matches this IP's traffic or takes precedence over an allow rule.");
    }
    if (item.intendedReachability !== "restrictiveControlPresent"
        || !observedKinds.has("publicNetworkAccessDisabled") && !observedKinds.has("inboundDenyRulePresent")) {
      explanation.push("The returned evidence is insufficient to describe a restrictive control for this attachment. Missing control evidence does not establish that inbound access is permitted.");
    }
  } else if (item.attachmentStatus === "noAttachmentObserved"
      && item.intendedReachability === "noAttachmentInEvidence") {
    explanation.push("This capture records no direct attachment for the public IP resource. Its current attachment and exposure require further evidence.");
  } else {
    explanation.push("The capture does not resolve a single attachment for this public IP resource. Attachment ambiguity or missing evidence prevents an assessment of the applicable controls.");
  }

  if (item.ipAddress === null) {
    explanation.push("The response provides no usable IP address for this inventory resource. Its address and address family remain unknown.");
  }
  if (hasCaptureGaps) {
    explanation.push("This snapshot has capture gaps. Additional public IPs, attachments, or controls may be absent from the assessment.");
  }
  explanation.push("Observed reachability remains not assessed. An end-to-end safety conclusion requires evidence of the effective traffic path and applicable controls.");
  return explanation;
}
