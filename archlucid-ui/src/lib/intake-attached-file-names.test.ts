import { describe, expect, it } from "vitest";

import { appendIntakeAttachedFileNames, extractAttachedIntakeFileNames } from "@/lib/intake-attached-file-names";

const GENERATED_BRIEF = [
  'Architecture review intake for "Retail API modernization review".',
  "Evaluate the attached materials for architecture structure, cost, compliance, security, and policy-pack violations.",
  "Treat each upload as architecture evidence unless a more specific category was supplied.",
].join(" ");

describe("extractAttachedIntakeFileNames", () => {
  it("reads dash-prefixed names from the generated intake brief", () => {
    const description = `${GENERATED_BRIEF}\n\nAttached files:\n- ARCHITECTURE_HANDBOOK.docx\n- network-topology.pdf`;

    expect(extractAttachedIntakeFileNames(description)).toEqual([
      "ARCHITECTURE_HANDBOOK.docx",
      "network-topology.pdf",
    ]);
  });

  it.each([
    ["Attached files:", "Attached files:"],
    ["Attached files:", "Attached architecture evidence:"],
    ["Attached architecture evidence:", "Attached files:"],
  ])(
    "keeps the final attachment list when an earlier example uses %s and the stored list uses %s",
    (exampleHeading, storedHeading) => {
      const description = [
        GENERATED_BRIEF,
        "",
        "Operator-provided architecture context:",
        "Prior ticket excerpt:",
        "",
        exampleHeading,
        "- old-topology.pdf",
        "",
        `${storedHeading}\n- current-topology.pdf\n- audit.txt`,
        "",
        "Operator-confirmed in-scope understanding:",
        "- Also in Scope: Private routing",
      ].join("\r\n");

      expect(extractAttachedIntakeFileNames(description)).toEqual(["current-topology.pdf", "audit.txt"]);
    },
  );

  it("returns empty when the brief has no attached-files section", () => {
    expect(extractAttachedIntakeFileNames(GENERATED_BRIEF)).toEqual([]);
    expect(extractAttachedIntakeFileNames(null)).toEqual([]);
    expect(extractAttachedIntakeFileNames("")).toEqual([]);
  });

  it("accepts the legacy attached-architecture-evidence heading", () => {
    expect(extractAttachedIntakeFileNames("Attached architecture evidence:\n- brief.md")).toEqual(["brief.md"]);
  });
});

describe("appendIntakeAttachedFileNames", () => {
  it("appends a dash-prefixed attached-files block", () => {
    const brief = "Vertex tenant migration with private networking goals.";

    expect(appendIntakeAttachedFileNames(brief, ["handbook.docx"])).toBe(
      `${brief}\n\nAttached files:\n- handbook.docx`,
    );
  });

  it("replaces an existing attached-files block", () => {
    const brief = "Review scope.\n\nAttached files:\n- old.pdf";

    expect(appendIntakeAttachedFileNames(brief, ["new.docx", "topology.pdf"])).toBe(
      "Review scope.\n\nAttached files:\n- new.docx\n- topology.pdf",
    );
  });
});
