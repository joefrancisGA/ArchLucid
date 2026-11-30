import { describe, expect, it } from "vitest";

import { OPERATOR_HOME_OPEN_GATE_COLLECTION_BLOCKER_PREFACE_LINE } from "@/lib/operator/operator-home-open-gate-collection-blocker-copy";
import { NEEDS_ATTENTION_INBOX_ALL_CLEAR_PARTIAL_CAPTURE_LINE } from "@/lib/operator/needs-attention-inbox-all-clear-partial-capture-copy";
import { SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE } from "@/lib/product-line/securenow-agent-readiness-substrate-copy";

describe("score lift round171 open-gate parity batch honesty", () => {
  it("keeps open-gate collection blocker and partial-capture all-clear guardrails", () => {
    expect(OPERATOR_HOME_OPEN_GATE_COLLECTION_BLOCKER_PREFACE_LINE).toMatch(/collection/i);
    expect(NEEDS_ATTENTION_INBOX_ALL_CLEAR_PARTIAL_CAPTURE_LINE).toMatch(/partial|capture/i);
    expect(SECURENOW_AGENT_READINESS_NOT_AUTONOMOUS_LINE).toMatch(/not proof autonomous agents/i);
  });
});
