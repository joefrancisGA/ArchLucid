import { describe, expect, it } from "vitest";

import { CONNECTION_STATUS_CLAIM_DISCIPLINE } from "@/lib/connection-status-evidence-copy";
import { INFRASTRUCTURE_ASK_INSUFFICIENT_EVIDENCE_HONESTY_LINE } from "@/lib/infra-evidence/infrastructure-ask-insufficient-evidence-honesty-copy";
import { SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE } from "@/lib/product-line/securenow-agent-readiness-substrate-copy";
import { WORKSPACE_HEALTH_POINT_IN_TIME_HONESTY_LINE } from "@/lib/insights/workspace-health-point-in-time-honesty-copy";

describe("score lift round169 infra-ask substrate batch honesty", () => {
  it("keeps Ask, connection status, workspace health, and agent readiness guardrails", () => {
    expect(INFRASTRUCTURE_ASK_INSUFFICIENT_EVIDENCE_HONESTY_LINE).toMatch(/insufficient/i);
    expect(CONNECTION_STATUS_CLAIM_DISCIPLINE).toMatch(/integrations?|connection/i);
    expect(WORKSPACE_HEALTH_POINT_IN_TIME_HONESTY_LINE).toMatch(/point-in-time/i);
    expect(SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE).toMatch(/not proof autonomous agents/i);
  });
});
