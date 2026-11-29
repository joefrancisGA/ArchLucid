import { describe, expect, it } from "vitest";

import {
  SECURENOW_ACCELERATOR_INDEX_FIXTURE_UNTIL_CAPTURE_LINE,
  SECURENOW_TIME_TO_VALUE_EXPLORE_STORED_PATHS_LEAD,
  SECURENOW_TIME_TO_VALUE_NOT_SLA_LINE,
} from "@/lib/product-line/securenow-time-to-value-next-step-copy";
import {
  PRODUCT_LINE_ROUTE_BLOCKED_ARCHITECTURE_TIME_TO_VALUE_LINE,
  PRODUCT_LINE_ROUTE_BLOCKED_SECURENOW_TIME_TO_VALUE_LINE,
} from "@/lib/product-line/product-line-route-blocked-time-to-value-copy";
import { ARCHITECTURE_REVIEW_NEW_TENANT_VS_SAMPLE_LINE } from "@/lib/architecture/architecture-review-new-tenant-vs-sample-copy";
import { ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LINE } from "@/lib/product-line/archlucid-sealed-review-buyer-path-copy";

describe("score lift round155 time-to-value honesty", () => {
  it("does not promise SLA, maturity scores, or sealed packages from navigation alone", () => {
    expect(SECURENOW_TIME_TO_VALUE_NOT_SLA_LINE).toMatch(/not a timed SLA/i);
    expect(SECURENOW_TIME_TO_VALUE_EXPLORE_STORED_PATHS_LEAD).toMatch(/not a maturity score/i);
    expect(SECURENOW_ACCELERATOR_INDEX_FIXTURE_UNTIL_CAPTURE_LINE).toMatch(/synthetic fixtures/i);
    expect(PRODUCT_LINE_ROUTE_BLOCKED_SECURENOW_TIME_TO_VALUE_LINE).toMatch(/Reader capture/i);
    expect(PRODUCT_LINE_ROUTE_BLOCKED_ARCHITECTURE_TIME_TO_VALUE_LINE).toMatch(/finalize/i);
    expect(ARCHITECTURE_REVIEW_NEW_TENANT_VS_SAMPLE_LINE).toMatch(/Sample walks/i);
    expect(ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LINE).toMatch(/tenant review/i);
  });
});
