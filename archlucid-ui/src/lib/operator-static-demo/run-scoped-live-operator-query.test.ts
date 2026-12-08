import { describe, expect, it } from "vitest";

import { CUSTOMER_INTAKE_SAMPLE_RUN_ID } from "@/lib/samples/customer-intake-modernization/definition";

import {
  shouldDisableLiveRunScopedOperatorQuery,
  SHOWCASE_PILOT_RUN_DELTAS_SKIPPED_MESSAGE,
} from "./run-scoped-live-operator-query";

describe("run-scoped-live-operator-query", () => {
  it("disables live operator queries for curated showcase slugs", () => {
    expect(shouldDisableLiveRunScopedOperatorQuery(CUSTOMER_INTAKE_SAMPLE_RUN_ID)).toBe(true);
  });

  it("allows live operator queries for uuid-like run ids", () => {
    expect(shouldDisableLiveRunScopedOperatorQuery("b6ab57c8-84b1-8ac6-28d8-d790efcd1dbf")).toBe(false);
  });

  it("documents the pilot-run-deltas skip message", () => {
    expect(SHOWCASE_PILOT_RUN_DELTAS_SKIPPED_MESSAGE).toContain("showcase");
  });
});