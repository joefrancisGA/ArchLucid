"use client";

import { RouteErrorFallback, type RouteErrorFallbackProps } from "@/components/RouteErrorFallback";
import { ErrorRecoveryCareerHonestyStrip } from "@/components/usability/ErrorRecoveryCareerHonestyStrip";

/** Show operator-specific recovery guidance below the workspace providers. */
export default function OperatorError(props: RouteErrorFallbackProps) {
  return (
    <RouteErrorFallback {...props}>
      <ErrorRecoveryCareerHonestyStrip />
    </RouteErrorFallback>
  );
}
