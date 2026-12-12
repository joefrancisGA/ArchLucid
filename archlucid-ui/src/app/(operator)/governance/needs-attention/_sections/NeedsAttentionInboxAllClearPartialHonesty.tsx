"use client";

import { SecureNowPartialCaptureRecoveryParagraph } from "@/components/product-line/SecureNowPartialCaptureRecoveryLinks";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowTimeToValueNextStepAuto } from "@/components/product-line/SecureNowTimeToValueNextStepAuto";
import { useLatestAnySnapshotId } from "@/hooks/use-latest-any-snapshot-id";
import { useLatestPartialCaptureSnapshotId } from "@/hooks/use-latest-partial-capture-snapshot-id";
import { NEEDS_ATTENTION_INBOX_ALL_CLEAR_NO_SNAPSHOT_SCOPE_LINE } from "@/lib/operator/needs-attention-inbox-all-clear-no-snapshot-scope-copy";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { NEEDS_ATTENTION_INBOX_ALL_CLEAR_PARTIAL_CAPTURE_LINE } from "@/lib/operator/needs-attention-inbox-all-clear-partial-capture-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type NeedsAttentionInboxAllClearPartialHonestyProps = {
  readonly allCountsZero: boolean;
};

export function NeedsAttentionInboxAllClearPartialHonesty(
  props: NeedsAttentionInboxAllClearPartialHonestyProps,
): React.JSX.Element | null {
  const partialCapture = useLatestSnapshotCaptureIsPartial(true);
  const partialCaptureSnapshotId = useLatestPartialCaptureSnapshotId(partialCapture);
  const anySnapshotId = useLatestAnySnapshotId(true);
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();

  if (!props.allCountsZero) {
    return null;
  }

  if (partialCapture) {
    return (
      <div className={cn("mt-4 space-y-3", OPERATOR_TYPOGRAPHY.helper)} data-testid="needs-attention-inbox-all-clear-partial-capture-substrates">
        <SecureNowPartialCaptureRecoveryParagraph
          testId="needs-attention-inbox-all-clear-partial-capture"
          partialCaptureSnapshotId={partialCaptureSnapshotId}
          returnPath={partialCaptureReturnPath}
          middleLine={NEEDS_ATTENTION_INBOX_ALL_CLEAR_PARTIAL_CAPTURE_LINE}
          cloudConnectionsTestId="needs-attention-inbox-all-clear-partial-capture-cloud"
          extractUploadTestId="needs-attention-inbox-all-clear-partial-capture-extract"
        />
        <SecureNowCuttingEdgeSubstrateAuto testId="needs-attention-inbox-all-clear-partial-capture-cutting-edge-substrate" />
        <SecureNowAgentReadinessSubstrateAuto testId="needs-attention-inbox-all-clear-partial-capture-agent-readiness-substrate" />
      </div>
    );
  }

  return (
    <div className={cn("mt-4 space-y-3", OPERATOR_TYPOGRAPHY.helper)} data-testid="needs-attention-inbox-all-clear-ttv">
      {anySnapshotId === null ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="needs-attention-inbox-all-clear-no-snapshot-scope">
          {NEEDS_ATTENTION_INBOX_ALL_CLEAR_NO_SNAPSHOT_SCOPE_LINE}
        </p>
      ) : null}
      <SecureNowTimeToValueNextStepAuto
        testId="needs-attention-inbox-all-clear-time-to-value-next-step"
        cloudConnectionsTestId="needs-attention-inbox-all-clear-time-to-value-cloud-connections"
        extractUploadTestId="needs-attention-inbox-all-clear-time-to-value-extract-upload"
      />
      <SecureNowCuttingEdgeSubstrateAuto testId="needs-attention-inbox-all-clear-cutting-edge-substrate" />
      <SecureNowAgentReadinessSubstrateAuto testId="needs-attention-inbox-all-clear-agent-readiness-substrate" />
    </div>
  );
}
