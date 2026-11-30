import { describe, expect, it } from "vitest";

import { SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE } from "@/lib/product-line/securenow-agent-readiness-substrate-copy";

describe("score lift round168 agent-readiness batch honesty", () => {
  it("agent readiness substrate copy stays non-autonomous", () => {
    expect(SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE).toMatch(/not proof autonomous agents/i);
  });
});