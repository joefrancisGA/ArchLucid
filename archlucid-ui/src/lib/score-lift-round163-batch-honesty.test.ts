import { describe, expect, it } from "vitest";

import { SECURENOW_QUOTE_PACKET_GUARDRAIL } from "@/lib/product-line/securenow-quote-packet-copy";
import { SECURENOW_REVIEWER_PACKET_NO_GO } from "@/lib/product-line/securenow-reviewer-packet-copy";
import { SECURENOW_PILOT_SPINE_GUARDRAIL } from "@/lib/product-line/securenow-pilot-spine-copy";
import { SECURENOW_RETURN_REASONS_GUARDRAIL } from "@/lib/product-line/securenow-return-reasons-copy";
import { SECURENOW_READOUT_PACK_GUARDRAIL } from "@/lib/product-line/securenow-readout-pack-copy";
import { ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LINE } from "@/lib/product-line/archlucid-sealed-review-buyer-path-copy";

describe("score lift round163 light-desk batch honesty", () => {
  it("keeps quote, reviewer, pilot spine, return, readout, and compare buyer-path guardrails", () => {
    expect(SECURENOW_QUOTE_PACKET_GUARDRAIL).toMatch(/quote-only|commerce/i);
    expect(SECURENOW_REVIEWER_PACKET_NO_GO).toMatch(/NO_GO/i);
    expect(SECURENOW_PILOT_SPINE_GUARDRAIL).toMatch(/customer evidence|commerce/i);
    expect(SECURENOW_RETURN_REASONS_GUARDRAIL).toMatch(/reminder|engagement/i);
    expect(SECURENOW_READOUT_PACK_GUARDRAIL).toMatch(/certify|commerce|Azure/i);
    expect(ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LINE).toMatch(/tenant review/i);
  });
});
