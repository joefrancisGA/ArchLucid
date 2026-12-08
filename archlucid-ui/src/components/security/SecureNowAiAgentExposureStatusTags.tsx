"use client";

import { StatusTag } from "@/components/ui/status-tag";
import {
  isSecureNowAiAgentExposureFinding,
  isSecureNowAiDeclaredInfluenceExposureFinding,
  isSecureNowAiEgressExposureFinding,
  isSecureNowAiRetrievalStoreWriteExposureFinding,
  SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL,
  type OperationalFindingMetadataRow,
} from "@/lib/product-line/securenow-ai-agent-exposure";

export type SecureNowAiAgentExposureStatusTagsProps = {
  readonly title?: string | null;
  readonly metadata?: ReadonlyArray<OperationalFindingMetadataRow> | null;
};

export function SecureNowAiAgentExposureStatusTags(props: SecureNowAiAgentExposureStatusTagsProps) {
  const showAgentExposure = isSecureNowAiAgentExposureFinding({
    title: props.title,
    metadata: props.metadata,
  });
  const showRetrievalWrite = isSecureNowAiRetrievalStoreWriteExposureFinding(props.metadata);
  const showEgress = isSecureNowAiEgressExposureFinding({
    title: props.title,
    metadata: props.metadata,
  });
  const showDeclaredInfluence = isSecureNowAiDeclaredInfluenceExposureFinding({
    title: props.title,
    metadata: props.metadata,
  });

  if (!showAgentExposure && !showRetrievalWrite && !showEgress && !showDeclaredInfluence) {
    return null;
  }

  return (
    <>
      {showAgentExposure ? (
        <StatusTag
          kind="needs-attention"
          label={SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL}
          data-testid="securenow-ai-agent-exposure-tag"
        />
      ) : null}
      {showRetrievalWrite ? (
        <StatusTag
          kind="needs-attention"
          label={SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL}
          data-testid="securenow-ai-retrieval-write-exposure-tag"
        />
      ) : null}
      {showEgress ? (
        <StatusTag
          kind="needs-attention"
          label={SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL}
          data-testid="securenow-ai-egress-exposure-tag"
        />
      ) : null}
      {showDeclaredInfluence ? (
        <StatusTag
          kind="needs-attention"
          label={SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL}
          data-testid="securenow-ai-declared-influence-exposure-tag"
        />
      ) : null}
    </>
  );
}