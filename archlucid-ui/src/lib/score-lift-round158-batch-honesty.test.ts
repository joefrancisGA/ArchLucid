import { describe, expect, it } from "vitest";

import { INFRASTRUCTURE_ASK_RANKED_PATH_TOPIC_REQUIRES_PATH_LINE } from "@/lib/infra-evidence/infrastructure-ask-ranked-path-topic-gate-copy";
import {
  SECURENOW_CUTTING_EDGE_ASK_BOUNDED_LINE,
  SECURENOW_CUTTING_EDGE_NOT_FRONTIER_LINE,
} from "@/lib/product-line/securenow-cutting-edge-substrate-copy";

describe("score lift round158 cutting-edge honesty", () => {
  it("gates RankedPath topic on path id and states bounded not-frontier discipline", () => {
    expect(INFRASTRUCTURE_ASK_RANKED_PATH_TOPIC_REQUIRES_PATH_LINE).toContain("path id");
    expect(INFRASTRUCTURE_ASK_RANKED_PATH_TOPIC_REQUIRES_PATH_LINE).toContain("handoff");
    expect(SECURENOW_CUTTING_EDGE_ASK_BOUNDED_LINE).toContain("stored path bundle");
    expect(SECURENOW_CUTTING_EDGE_NOT_FRONTIER_LINE).toContain("not retrained");
  });
});
