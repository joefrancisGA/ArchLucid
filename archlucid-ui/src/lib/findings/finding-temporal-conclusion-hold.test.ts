import { describe, expect, it } from "vitest";

import cases from "../../../../tests/assurance/fnd135/finding-conclusion-surfaces.json";
import { mapFindingInspectApiPayload } from "./finding-inspect-payload-map";
import { describeTemporalConclusionHold } from "./finding-temporal-conclusion-hold";

describe("FND-135 finding conclusion surface fixture", () => {
  it.each(cases)("presents $name without inferring verification from an absent marker", (row) => {
    const raw: Record<string, unknown> = {
      findingId: row.name,
      typedPayload: { temporalConclusionHold: "incompatible" },
      trustLabel: "EvidenceBacked",
    };
    if (row.expectedHold !== null) raw.temporalConclusionHold = row.expectedHold;
    const model = mapFindingInspectApiPayload(raw);
    expect(model.temporalConclusionHold).toBe(row.expectedHold);
    expect(describeTemporalConclusionHold(model.temporalConclusionHold)).toBe(row.expectedUiReason);
  });

  it("treats an unrecognized non-null API hold as insufficient evidence", () => {
    expect(mapFindingInspectApiPayload({ temporalConclusionHold: "unexpected" }).temporalConclusionHold).toBe("unknown");
  });
});
