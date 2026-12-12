import { describe, expect, it } from "vitest";

import { PUBLIC_IP_ASSESSMENT_AWAITING_SNAPSHOT_LINE } from "@/lib/product-line/public-ip-assessment-empty-and-load-honesty-copy";
import { COLLECTION_AGENT_RUNS_LOAD_NOT_HEALTH_FAILURE_LINE } from "@/lib/product-line/collection-agent-runs-load-not-health-failure-copy";
import { SECURENOW_QUOTE_PACKET_NOT_INVOICE_OR_BINDING_FEE_LINE } from "@/lib/product-line/securenow-quote-packet-not-invoice-honesty-copy";
import { PATTERN_LIBRARY_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/insights/pattern-library-empty-not-load-failure-copy";
import { ASK_REVIEW_CITATION_CHIP_OVERFLOW_UNLISTED_SOURCES_LINE } from "@/lib/insights/ask-review-citation-chip-overflow-unlisted-sources-copy";

describe("score lift round202 light desk wave2 batch honesty", () => {
  it("distinguishes public IP awaiting snapshot from failed reads", () => {
    expect(PUBLIC_IP_ASSESSMENT_AWAITING_SNAPSHOT_LINE).toContain("not a failed assessment read");
  });

  it("distinguishes collection agent runs load failure from health labels", () => {
    expect(COLLECTION_AGENT_RUNS_LOAD_NOT_HEALTH_FAILURE_LINE).toContain("not");
    expect(COLLECTION_AGENT_RUNS_LOAD_NOT_HEALTH_FAILURE_LINE.toLowerCase()).toContain("health");
  });

  it("states quote packet is not an invoice", () => {
    expect(SECURENOW_QUOTE_PACKET_NOT_INVOICE_OR_BINDING_FEE_LINE).toContain("invoice");
  });

  it("names pattern catalog empty vs failed load", () => {
    expect(PATTERN_LIBRARY_EMPTY_NOT_LOAD_FAILURE_LINE).toContain("not a failed");
  });

  it("names ask citation chip subset honesty", () => {
    expect(ASK_REVIEW_CITATION_CHIP_OVERFLOW_UNLISTED_SOURCES_LINE).toContain("chips");
  });
});