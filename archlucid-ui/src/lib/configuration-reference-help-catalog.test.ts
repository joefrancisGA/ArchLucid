import { describe, expect, it } from "vitest";

import {
  countConfigurationReferenceHelpCatalogKeys,
  filterConfigurationReferenceHelpCatalogMarkdown,
} from "@/lib/configuration-reference-help-catalog";

const SAMPLE_MARKDOWN = `# Keys

| Key | Description |
| --- | --- |
| ArchLucid__Auth__Mode | Auth mode |
| ConnectionStrings__Default | Database |
| Feature__Pilot | Pilot flag |
`;

describe("configuration-reference-help-catalog", () => {
  it("counts configuration key table rows", () => {
    expect(countConfigurationReferenceHelpCatalogKeys(SAMPLE_MARKDOWN)).toBe(3);
  });

  it("filters table rows by query", () => {
    const filtered = filterConfigurationReferenceHelpCatalogMarkdown(SAMPLE_MARKDOWN, "auth");

    expect(filtered).toContain("ArchLucid__Auth__Mode");
    expect(filtered).not.toContain("ConnectionStrings__Default");
    expect(countConfigurationReferenceHelpCatalogKeys(filtered)).toBe(1);
  });
});

const MIXED_TABLE_MARKDOWN = [
  "# Configuration",
  "",
  "| Key / area | Pilot value |",
  "| :--- | ---: |",
  "| Storage | Database |",
  "| Cache | Memory |",
  "",
  "| Profile | Boundary |",
  "| --- | --- |",
  "| Local | Developer only |",
  "| Pilot | Production-like |",
  "",
  "| Section | Key | Default |",
  "| --- | --- | --- |",
  "| Review | ReviewMode | Manual |",
  "",
  "Supporting notes outside the tables.",
  "",
  "```markdown",
  "| Key | Example |",
  "| --- | --- |",
  "| ExampleOnly | Code sample |",
  "```",
].join("\n");

describe("configuration reference tables with different headers", () => {
  it("counts data rows but excludes headings and fenced examples", () => {
    expect(countConfigurationReferenceHelpCatalogKeys(MIXED_TABLE_MARKDOWN)).toBe(5);
  });

  it("filters across table headings and keeps the surviving heading and divider", () => {
    const result = filterConfigurationReferenceHelpCatalogMarkdown(MIXED_TABLE_MARKDOWN, " MEMORY ");

    expect(result).toContain("| Key / area | Pilot value |\n| :--- | ---: |\n| Cache | Memory |");
    expect(result).not.toContain("| Storage |");
    expect(result).not.toContain("| Profile |");
    expect(result).not.toContain("| Section |");
    expect(result).toContain("Supporting notes outside the tables.");
    expect(result).toContain("```markdown\n| Key | Example |\n| --- | --- |\n| ExampleOnly | Code sample |\n```");
    expect(countConfigurationReferenceHelpCatalogKeys(result)).toBe(1);
  });

  it("finds entries in the Section / Key table", () => {
    const result = filterConfigurationReferenceHelpCatalogMarkdown(MIXED_TABLE_MARKDOWN, "reviewmode");

    expect(result).toContain("| Section | Key | Default |\n| --- | --- | --- |\n| Review | ReviewMode | Manual |");
    expect(countConfigurationReferenceHelpCatalogKeys(result)).toBe(1);
  });

  it("counts zero matching entries when a term appears only in an example or header", () => {
    const result = filterConfigurationReferenceHelpCatalogMarkdown(MIXED_TABLE_MARKDOWN, "ExampleOnly");

    expect(result).toContain("| ExampleOnly | Code sample |");
    expect(countConfigurationReferenceHelpCatalogKeys(result)).toBe(0);
    expect(countConfigurationReferenceHelpCatalogKeys(
      filterConfigurationReferenceHelpCatalogMarkdown(MIXED_TABLE_MARKDOWN, "boundary"),
    )).toBe(0);
  });

  it("leaves an unfiltered catalog byte-for-byte unchanged", () => {
    const crlf = MIXED_TABLE_MARKDOWN.replaceAll("\n", "\r\n");

    expect(filterConfigurationReferenceHelpCatalogMarkdown(crlf, "   ")).toBe(crlf);
    expect(countConfigurationReferenceHelpCatalogKeys(crlf)).toBe(5);
  });
});
