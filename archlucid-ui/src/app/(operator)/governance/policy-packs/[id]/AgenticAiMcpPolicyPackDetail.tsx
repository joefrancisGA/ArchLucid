"use client";

import type { PolicyPack, PolicyPackContentDocument } from "@/types/policy-packs";

import { AgenticAiMcpProofDispositionSection } from "./AgenticAiMcpProofDispositionSection";
import { PolicyPackGenericDetail } from "./PolicyPackGenericDetail";

type AgenticAiMcpPolicyPackDetailProps = {
  readonly policyPackId: string;
  readonly packRecord: PolicyPack | null;
  readonly packContent: PolicyPackContentDocument | null;
  readonly isEnabled: boolean;
  readonly isGloballyActive: boolean;
  readonly scopedReviewId: string;
  readonly packsHubHref: string;
  readonly findingsHref: string;
};

export function AgenticAiMcpPolicyPackDetail(props: AgenticAiMcpPolicyPackDetailProps): React.JSX.Element | null {
  const { packRecord } = props;

  if (packRecord === null)
    return null;

  return (
    <PolicyPackGenericDetail
      policyPackId={props.policyPackId}
      packRecord={packRecord}
      packContent={props.packContent}
      isEnabled={props.isEnabled}
      isGloballyActive={props.isGloballyActive}
      scopedReviewId={props.scopedReviewId}
      packsHubHref={props.packsHubHref}
      additionalSections={<AgenticAiMcpProofDispositionSection scopedReviewId={props.scopedReviewId} />}
    />
  );
}