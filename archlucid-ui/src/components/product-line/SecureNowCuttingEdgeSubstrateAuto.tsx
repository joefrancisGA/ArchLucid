"use client";

import { SecureNowCuttingEdgeSubstrateStrip } from "@/components/product-line/SecureNowCuttingEdgeSubstrateStrip";
import { SecureNowSubstrateExecutionModeUnavailableStrip } from "@/components/product-line/SecureNowSubstrateExecutionModeUnavailableStrip";
import { useAgentExecutionMode } from "@/hooks/use-agent-execution-mode";
import { SECURENOW_CUTTING_EDGE_EXECUTION_MODE_UNAVAILABLE_LINE } from "@/lib/product-line/securenow-cutting-edge-execution-mode-unavailable-copy";
import { resolveSecureNowCuttingEdgeSubstrate } from "@/lib/product-line/resolve-securenow-cutting-edge-substrate";

export type SecureNowCuttingEdgeSubstrateAutoProps = {
  readonly testId: string;
  readonly enabled?: boolean;
};

export function SecureNowCuttingEdgeSubstrateAuto(
  props: SecureNowCuttingEdgeSubstrateAutoProps,
): React.JSX.Element | null {
  const enabled = props.enabled !== false;
  const executionMode = useAgentExecutionMode();

  if (!enabled || executionMode.isLoading) {
    return null;
  }

  if (executionMode.mode === null) {
    return (
      <SecureNowSubstrateExecutionModeUnavailableStrip
        testId={props.testId}
        line={SECURENOW_CUTTING_EDGE_EXECUTION_MODE_UNAVAILABLE_LINE}
        ariaLabel="SecureNow cutting-edge AI substrate unavailable"
      />
    );
  }

  const substrate = resolveSecureNowCuttingEdgeSubstrate(executionMode.mode);

  if (substrate === null) {
    return null;
  }

  return <SecureNowCuttingEdgeSubstrateStrip testId={props.testId} substrate={substrate} />;
}