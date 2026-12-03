import { describe, expect, it } from "vitest";

import { CONNECTION_STATUS_CLAIM_DISCIPLINE } from "@/lib/connection-status-evidence-copy";
import { SPONSOR_WORKSPACE_HEALTH_CLAIM_DISCIPLINE } from "@/lib/sponsor/sponsor-workspace-health-page-copy";
import { SECURENOW_FIRST_HOUR_GUARDRAIL } from "@/lib/product-line/securenow-first-hour-copy";
import { SECURENOW_PILOT_DECISION_GUARDRAIL } from "@/lib/product-line/securenow-pilot-decision-copy";

describe("score lift round161 light-desk batch honesty", () => {
  it("keeps connection status, workspace health, first hour, and pilot decision guardrails", () => {
    expect(CONNECTION_STATUS_CLAIM_DISCIPLINE).toMatch(/integrations?|connection/i);
    expect(SPONSOR_WORKSPACE_HEALTH_CLAIM_DISCIPLINE).toMatch(/point in time|KPI/i);
    expect(SECURENOW_FIRST_HOUR_GUARDRAIL).toMatch(/NO_GO|beta/i);
    expect(SECURENOW_PILOT_DECISION_GUARDRAIL).toMatch(/billing|beta GO|quote|release gates/i);
  });
});
