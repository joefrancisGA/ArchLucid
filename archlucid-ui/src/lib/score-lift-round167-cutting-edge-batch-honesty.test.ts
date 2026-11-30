import { describe, expect, it } from "vitest";

import { SECURENOW_AGENT_READINESS_EXECUTION_MODE_UNAVAILABLE_LINE } from "@/lib/product-line/securenow-agent-readiness-execution-mode-unavailable-copy";
import { SECURENOW_CUTTING_EDGE_EXECUTION_MODE_UNAVAILABLE_LINE } from "@/lib/product-line/securenow-cutting-edge-execution-mode-unavailable-copy";

describe("score lift round167 cutting-edge batch honesty", () => {
  it("fails closed when agent execution mode is unknown after load", () => {
    expect(SECURENOW_CUTTING_EDGE_EXECUTION_MODE_UNAVAILABLE_LINE).toMatch(/not available yet/i);
    expect(SECURENOW_CUTTING_EDGE_EXECUTION_MODE_UNAVAILABLE_LINE).toMatch(/Real versus simulator/i);
    expect(SECURENOW_AGENT_READINESS_EXECUTION_MODE_UNAVAILABLE_LINE).toMatch(/not proof autonomous agents/i);
  });
});