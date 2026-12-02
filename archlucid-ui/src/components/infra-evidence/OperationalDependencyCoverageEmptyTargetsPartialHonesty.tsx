"use client";

import { SecureNowInfraPartialCaptureStrip } from "@/components/product-line/SecureNowInfraPartialCaptureStrip";
import { OPERATIONAL_DEPENDENCY_COVERAGE_EMPTY_TARGETS_PARTIAL_CAPTURE_LINE } from "@/lib/infra-evidence/operational-dependency-coverage-empty-targets-partial-capture-copy";

export type OperationalDependencyCoverageEmptyTargetsPartialHonestyProps = {
  enabled: boolean;
};

export function OperationalDependencyCoverageEmptyTargetsPartialHonesty(
  props: OperationalDependencyCoverageEmptyTargetsPartialHonestyProps,
): React.JSX.Element | null {
  if (!props.enabled) {
    return null;
  }

  return (
    <SecureNowInfraPartialCaptureStrip
      testId="operational-dependency-coverage-empty-targets-partial-capture"
      middleLine={OPERATIONAL_DEPENDENCY_COVERAGE_EMPTY_TARGETS_PARTIAL_CAPTURE_LINE}
      cloudConnectionsTestId="operational-dependency-coverage-empty-targets-partial-capture-cloud"
      extractUploadTestId="operational-dependency-coverage-empty-targets-partial-extract"
    />
  );
}
