import { describe, expect, it } from "vitest";

import {
  countWords,
  shouldUseSectionLevelNarrativeDisclosure,
  truncateMarkdownPreservingStructure,
} from "@/lib/architecture/architecture-structured-narrative";

describe("architecture structured narrative helpers", () => {
  it("counts words in narrative text", () => {
    expect(countWords("one two three")).toBe(3);
    expect(countWords("  ")).toBe(0);
  });

  it("truncates long narrative while preserving markdown line breaks", () => {
    const words = Array.from({ length: 240 }, (_, index) => `word${index}`).join(" ");
    const markdown = `## Sponsor report\n\n${words}\n\n## Risks\n\n- Partner outage`;
    const result = truncateMarkdownPreservingStructure(markdown, 200);

    expect(result.truncated).toBe(true);
    expect(result.preview).toContain("## Sponsor report");
    expect(result.preview).not.toContain("## Risks");
    expect(result.preview).toContain("\n");
    expect(result.preview).not.toMatch(/^## Sponsor report word0 word1/);
  });

  it("does not truncate a code block at an internal blank line", () => {
    const markdown = [
      "Intro sentence.",
      "",
      "```text",
      "first example",
      "",
      "second example",
      "```",
      "",
      "More narrative follows here.",
    ].join("\n");

    expect(truncateMarkdownPreservingStructure(markdown, 6)).toEqual({
      preview: "Intro sentence.",
      truncated: true,
    });
  });

  it("does not split a preview at a heading-like line inside a code fence", () => {
    const firstSection = [
      "## Intro",
      "",
      "```text",
      "## Shell comment",
      "```",
    ].join("\n");
    const markdown = [firstSection, "## Coverage\n\nLengthy coverage notes follow."].join("\n\n");

    expect(truncateMarkdownPreservingStructure(markdown, 10)).toEqual({
      preview: firstSection,
      truncated: true,
    });
  });

  it("does not count heading-like code as sections for the disclosure label", () => {
    const markdown = [
      "## Intro",
      "",
      "```text",
      "## Not a heading",
      "## Neither is this",
      "```",
      "",
      "## Final",
      "An actual final section.",
    ].join("\r\n");

    expect(shouldUseSectionLevelNarrativeDisclosure(markdown, 5)).toBe(false);
  });

  it("keeps short markdown unchanged", () => {
    const markdown = "## Scope\n\nPrivate networking only.";
    const result = truncateMarkdownPreservingStructure(markdown, 200);

    expect(result.truncated).toBe(false);
    expect(result.preview).toBe(markdown);
  });
});
