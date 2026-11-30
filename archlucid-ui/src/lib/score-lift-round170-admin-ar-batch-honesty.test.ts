import { describe, expect, it } from "vitest";

import { SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE } from "@/lib/product-line/securenow-agent-readiness-substrate-copy";
import { SECURENOW_QUOTE_PACKET_GUARDRAIL } from "@/lib/product-line/securenow-quote-packet-copy";
import { SECURENOW_AGENT_READINESS_EXECUTION_MODE_UNAVAILABLE_LINE } from "@/lib/product-line/securenow-agent-readiness-execution-mode-unavailable-copy";

describe("score lift round170 admin AR batch honesty", () => {
  it("keeps agent readiness non-autonomous and quote procurement guardrails", () => {
    expect(SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE).toMatch(/not proof autonomous agents/i);
    expect(SECURENOW_AGENT_READINESS_EXECUTION_MODE_UNAVAILABLE_LINE).toMatch(/execution mode/i);
    expect(SECURENOW_QUOTE_PACKET_GUARDRAIL).toMatch(/quote-only|commerce/i);
  });
});
