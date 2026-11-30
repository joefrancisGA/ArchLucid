"use client";

import { SecureNowInfraPartialCaptureStrip } from "@/components/product-line/SecureNowInfraPartialCaptureStrip";
import { useLatestPartialCaptureSnapshotId } from "@/hooks/use-latest-partial-capture-snapshot-id";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { OPERATIONAL_DEPENDENCY_COVERAGE_EMPTY_TARGETS_PARTIAL_CAPTURE_LINE } from "@/lib/infra-evidence/operational-dependency-coverage-empty-targets-partial-capture-copy";

export type OperationalDependencyCoverageEmptyTargetsPartialHonestyProps = {
  enabled: boolean;
};

export function OperationalDependencyCoverageEmptyTargetsPartialHonesty(
  props: OperationalDependencyCoverageEmptyTargetsPartialHonestyProps,
): React.JSX.Element | null {
  const partialCapture = useLatestSnapshotCaptureIsPartial(props.enabled);
  const partialCaptureSnapshotId = useLatestPartialCaptureSnapshotId(partialCapture);
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();

  if (!props.enabled || !partialCapture) {
    return null;
  }

  return (
    <SecureNowInfraPartialCaptureStrip
      testId="operational-dependency-coverage-empty-targets-partial-capture"
      partialCaptureSnapshotId={partialCaptureSnapshotId}
      returnPath={partialCaptureReturnPath}
      middleLine={OPERATIONAL_DEPENDENCY_COVERAGE_EMPTY_TARGETS_PARTIAL_CAPTURE_LINE}
      cloudConnectionsTestId="operational-dependency-coverage-empty-targets-partial-capture-cloud"
      extractUploadTestId="operational-dependency-coverage-empty-targets-partial-extract"
    />
  );
}