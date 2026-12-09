import { describe, expect, it } from "vitest";

import { resolveBuyerGoldenJourneyNav } from "@/lib/buyer/buyer-golden-journey-nav";
import { RETIRED_CLI_USAGE_INTERNAL_PATH } from "@/lib/cli-usage-help-route";
import { CLI_USAGE_HELP_ROUTE_METADATA } from "@/lib/cli-usage-help-route-metadata";

describe("ASPECTS-FE-D-48701-golden-journey-unscoped-sealed-record", () => {
  it("returns null for non-curated manifest detail routes", () => {
    expect(resolveBuyerGoldenJourneyNav("/governance/sealed-records/00000000-0000-0000-0000-000000000001")).toBeNull();
  });
});

describe("ASPECTS-FE-D-48765-cli-usage-retired-path-redirect-comment-mismatch", () => {
  it("documents removed internal route without implying a redirect", () => {
    expect(RETIRED_CLI_USAGE_INTERNAL_PATH).toBe("/internal/cli-usage");
    expect(CLI_USAGE_HELP_ROUTE_METADATA.description).not.toMatch(/redirect/i);
  });
});