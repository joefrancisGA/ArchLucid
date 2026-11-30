"use client";

import { SecureNowAgentReadinessSubstrateStrip } from "@/components/product-line/SecureNowAgentReadinessSubstrateStrip";
import { SecureNowSubstrateExecutionModeUnavailableStrip } from "@/components/product-line/SecureNowSubstrateExecutionModeUnavailableStrip";
import { useAgentExecutionMode } from "@/hooks/use-agent-execution-mode";
import { SECURENOW_AGENT_READINESS_EXECUTION_MODE_UNAVAILABLE_LINE } from "@/lib/product-line/securenow-agent-readiness-execution-mode-unavailable-copy";
import { resolveSecureNowAgentReadinessSubstrate } from "@/lib/product-line/resolve-securenow-agent-readiness-substrate";

export type SecureNowAgentReadinessSubstrateAutoProps = {
  readonly testId: string;
  readonly enabled?: boolean;
};

export function SecureNowAgentReadinessSubstrateAuto(
  props: SecureNowAgentReadinessSubstrateAutoProps,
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
        line={SECURENOW_AGENT_READINESS_EXECUTION_MODE_UNAVAILABLE_LINE}
        ariaLabel="SecureNow agent readiness unavailable"
      />
    );
  }

  const substrate = resolveSecureNowAgentReadinessSubstrate(executionMode.mode);

  if (substrate === null) {
    return null;
  }

  return <SecureNowAgentReadinessSubstrateStrip testId={props.testId} substrate={substrate} />;
}

