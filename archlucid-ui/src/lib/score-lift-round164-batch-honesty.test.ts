import { describe, expect, it } from "vitest";

import { SECURENOW_SELF_SERVICE_GUARDRAIL } from "@/lib/product-line/securenow-self-service-copy";
import { SECURENOW_FIRST_HOUR_GUARDRAIL } from "@/lib/product-line/securenow-first-hour-copy";
import { SECURENOW_ACCELERATOR_INDEX_GUARDRAIL } from "@/lib/product-line/securenow-accelerator-index-copy";
import { SECURENOW_SCENARIO_WALKS_GUARDRAIL } from "@/lib/product-line/securenow-scenario-walks-copy";
import { ARCHLUCID_SEALED_REVIEW_COMPARE_HREF } from "@/lib/product-line/archlucid-sealed-review-buyer-path-copy";

describe("score lift round164 light-desk batch honesty", () => {
  it("keeps self-service, first hour, accelerator, walks, and compare buyer-path guardrails", () => {
    expect(SECURENOW_SELF_SERVICE_GUARDRAIL).toMatch(/support SLA|NO_GO/i);
    expect(SECURENOW_FIRST_HOUR_GUARDRAIL).toMatch(/NO_GO|beta/i);
    expect(SECURENOW_ACCELERATOR_INDEX_GUARDRAIL).toMatch(/fixture|NO_GO/i);
    expect(SECURENOW_SCENARIO_WALKS_GUARDRAIL).toMatch(/customer evidence|fixture/i);
    expect(ARCHLUCID_SEALED_REVIEW_COMPARE_HREF).toBe("/insights/compare-two-reviews");
  });
});
