import { describe, expect, it } from "vitest";

import { SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE } from "@/lib/product-line/securenow-agent-readiness-substrate-copy";
import { SECURENOW_CUTTING_EDGE_NOT_FRONTIER_LINE } from "@/lib/product-line/securenow-cutting-edge-substrate-copy";

describe("score lift round172 CE+AR pairing batch honesty", () => {
  it("keeps paired substrate copy bounded", () => {
    expect(SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE).toMatch(/not proof autonomous agents/i);
    expect(SECURENOW_CUTTING_EDGE_NOT_FRONTIER_LINE).toMatch(/not general-purpose frontier/i);
  });
});
