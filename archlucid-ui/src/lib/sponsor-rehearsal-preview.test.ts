import { describe, expect, it } from "vitest";

import {
  buildSponsorRehearsalPreview,
  listSponsorRehearsalSectionIds,
  SPONSOR_REHEARSAL_CAUTION,
  SPONSOR_REHEARSAL_SECTION_ORDER,
} from "@/lib/sponsor-rehearsal-preview";

describe("sponsor-rehearsal-preview (TB-2208)", () => {
  it("lists the four rehearsal sections in order", () => {
    expect(listSponsorRehearsalSectionIds()).toEqual(SPONSOR_REHEARSAL_SECTION_ORDER);
    expect(listSponsorRehearsalSectionIds()).toEqual([
      "sponsor-report",
      "key-findings-plain-english",
      "residual-risks",
      "what-is-excluded",
    ]);
  });

  it("returns honest empty copy when data is missing", () => {
    const preview = buildSponsorRehearsalPreview({});

    expect(preview.caution).toBe(SPONSOR_REHEARSAL_CAUTION);
    expect(preview.sections).toHaveLength(4);
    expect(preview.sections.every((section) => section.id.length > 0)).toBe(true);

    const byId = Object.fromEntries(preview.sections.map((section) => [section.id, section]));

    expect(byId["sponsor-report"].isEmpty).toBe(true);
    expect(byId["sponsor-report"].body).toMatch(/available yet/i);
    expect(byId["key-findings-plain-english"].isEmpty).toBe(true);
    expect(byId["residual-risks"].isEmpty).toBe(true);
    expect(byId["what-is-excluded"].isEmpty).toBe(true);
    expect(byId["what-is-excluded"].body).toBe("Exclusion notes were not stored for this rehearsal preview.");
  });

  it("reuses synopsis and plain-English finding builder content when present", () => {
    const preview = buildSponsorRehearsalPreview({
      packageTitle: "Claims intake review",
      synopsisParagraph: "2 accepted, 1 deferred. 1 finding still undisposed.",
      findings: [
        {
          title: "Public ingress",
          message: "Ingress is exposed to the public internet.",
          severity: "High",
          residualRisk: "Accepted with weekly sampling.",
        },
      ],
      excludedNotes: ["Internal CLI usage metrics"],
    });

    const byId = Object.fromEntries(preview.sections.map((section) => [section.id, section]));

    expect(byId["sponsor-report"].isEmpty).toBe(false);
    expect(byId["sponsor-report"].body).toContain("Claims intake review");
    expect(byId["sponsor-report"].body).toContain("2 accepted");
    expect(byId["key-findings-plain-english"].isEmpty).toBe(false);
    expect(byId["key-findings-plain-english"].body).toContain("High finding: Public ingress");
    expect(byId["key-findings-plain-english"].body).toContain("Stored severity reads as high");
    expect(byId["residual-risks"].isEmpty).toBe(false);
    expect(byId["residual-risks"].body).toContain("weekly sampling");
    expect(byId["what-is-excluded"].body).toContain("Internal CLI usage metrics");
  });

  it("labels stored-empty exclusion notes separately from omitted notes", () => {
    const preview = buildSponsorRehearsalPreview({ excludedNotes: [] });
    const section = preview.sections.find((row) => row.id === "what-is-excluded");

    expect(section?.isEmpty).toBe(true);
    expect(section?.body).toContain("stored empty");
  });

  it("labels null findings and residual inputs as not stored", () => {
    const preview = buildSponsorRehearsalPreview({
      findings: null,
      residualRiskNotes: null,
    });

    const byId = Object.fromEntries(preview.sections.map((section) => [section.id, section]));

    expect(byId["key-findings-plain-english"].body).toContain("Findings list was not stored");
    expect(byId["residual-risks"].body).toContain("Residual-risk notes were not stored");
  });

  it("prefers explicit SponsorReport over synopsis", () => {
    const preview = buildSponsorRehearsalPreview({
      SponsorReport: "Board-ready summary paragraph.",
      synopsisParagraph: "Working synopsis should not win.",
    });

    expect(preview.sections[0].body).toBe("Board-ready summary paragraph.");
  });

  it("lists an overlapping stored residual risk once and preserves distinct risks", () => {
    const preview = buildSponsorRehearsalPreview({
      residualRiskNotes: ["  Weekly sampling remains required.  ", "Quarterly review remains required."],
      findings: [
        {
          title: "Network control upkeep",
          message: "Keep sampling after deployment.",
          severity: "High",
          residualRisk: "Weekly sampling remains required.",
        },
      ],
    });

    const section = preview.sections.find((row) => row.id === "residual-risks");
    expect(section?.isEmpty).toBe(false);
    expect(section?.body.split("\n")).toEqual([
      "• Weekly sampling remains required.",
      "• Quarterly review remains required.",
    ]);
  });
});