"use client";

import { useLatestPartialCaptureSnapshotId } from "@/hooks/use-latest-partial-capture-snapshot-id";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { AWS_CLOUD_CONNECTIONS_PARTIAL_CAPTURE_INTRO_LINE } from "@/lib/integrations/aws-cloud-connections-partial-capture-copy";

import { SecureNowPartialCaptureRecoveryParagraph } from "./SecureNowPartialCaptureRecoveryLinks";

/** AWS cloud connections — partial capture recovery strip. */
export function SecureNowAwsCloudConnectionsPartialCaptureStrip(): React.JSX.Element | null {
  const partialCapture = useLatestSnapshotCaptureIsPartial(true);
  const partialCaptureSnapshotId = useLatestPartialCaptureSnapshotId(partialCapture);
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();

  if (!partialCapture) {
    return null;
  }

  return (
    <SecureNowPartialCaptureRecoveryParagraph
      testId="aws-cloud-connections-partial-capture"
      partialCaptureSnapshotId={partialCaptureSnapshotId}
      returnPath={partialCaptureReturnPath}
      middleLine={AWS_CLOUD_CONNECTIONS_PARTIAL_CAPTURE_INTRO_LINE}
      cloudConnectionsTestId="aws-cloud-connections-partial-capture-cloud-connections"
      extractUploadTestId="aws-cloud-connections-partial-capture-extract-upload"
    />
  );
}