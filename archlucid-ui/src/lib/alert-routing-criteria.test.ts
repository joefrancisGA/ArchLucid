import { describe, expect, it } from "vitest";

import {
  formatAlertRoutingCriteriaSummary,
  mergeAlertRoutingCriteriaIntoMetadata,
  parseAlertRoutingCriteriaFromMetadata,
  parseTagsInput,
} from "./alert-routing-criteria";

describe("alert-routing-criteria", () => {
  it("round-trips routing criteria in metadataJson", () => {
    const merged = mergeAlertRoutingCriteriaIntoMetadata("{}", {
      severities: ["High"],
      findingTypes: ["Security"],
      tags: ["phi"],
    });

    expect(parseAlertRoutingCriteriaFromMetadata(merged)).toEqual({
      severities: ["High"],
      findingTypes: ["Security"],
      tags: ["phi"],
    });
  });

  it("formats empty criteria summary", () => {
    expect(formatAlertRoutingCriteriaSummary({ severities: [], findingTypes: [], tags: [] })).toContain(
      "minimum severity only",
    );
  });

  it("parses comma-separated tags", () => {
    expect(parseTagsInput("phi, prod\nsecurity")).toEqual(["phi", "prod", "security"]);
  });

  it("formats criteria summary with readable category labels", () => {
    expect(
      formatAlertRoutingCriteriaSummary({
        severities: [],
        findingTypes: ["TopologyGap"],
        tags: ["PHI"],
      }),
    ).toContain("Architecture structure gap");
  });

  it("clears routing criteria without dropping unrelated metadata", () => {
    const metadata = JSON.stringify({
      deliveryLabel: "Operations",
      routingCriteria: { severities: ["High"], findingTypes: [], tags: ["prod"] },
    });

    const cleared = mergeAlertRoutingCriteriaIntoMetadata(metadata, {
      severities: [],
      findingTypes: [],
      tags: [],
    });

    expect(JSON.parse(cleared)).toEqual({ deliveryLabel: "Operations" });
  });
});
