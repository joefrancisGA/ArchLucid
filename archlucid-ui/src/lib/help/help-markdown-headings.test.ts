import { describe, expect, it } from "vitest";

import { extractHelpMarkdownHeadings } from "@/lib/help/help-markdown-headings";

describe("extractHelpMarkdownHeadings", () => {
  it("omits headings inside <details> blocks without dropping surrounding headings", () => {
    const headings = extractHelpMarkdownHeadings([
      "## Start here {#start}",
      "",
      "<details>",
      "<summary>Advanced</summary>",
      "",
      "## Hidden section {#hidden}",
      "### Hidden topic {#hidden-topic}",
      "</details>",
      "",
      "## Next steps {#next}",
    ].join("\n"));

    expect(headings).toEqual([
      { level: 2, id: "start", title: "Start here" },
      { level: 2, id: "next", title: "Next steps" },
    ]);
  });

  it.each(["```", "~~~"])(
    "does not index %s fenced examples or let them consume real heading anchors",
    (fence) => {
      const headings = extractHelpMarkdownHeadings([
        "## Start here",
        `${fence}markdown`,
        "## Next steps",
        "### Literal subsection",
        fence,
        "## Next steps",
        "### Real subsection",
      ].join("\n"));

      expect(headings).toEqual([
        { level: 2, id: "start-here", title: "Start here" },
        { level: 2, id: "next-steps", title: "Next steps" },
        { level: 3, id: "real-subsection", title: "Real subsection" },
      ]);
    },
  );

  it("keeps longer code fences open through shorter and mismatched delimiters", () => {
    const headings = extractHelpMarkdownHeadings([
      "````markdown",
      "```",
      "## Still code",
      "~~~~",
      "### Also code",
      "```` not a closer",
      "## Still not a heading",
      "````",
      "## Actual heading {#actual}",
    ].join("\n"));

    expect(headings).toEqual([{ level: 2, id: "actual", title: "Actual heading" }]);
  });

  it("extracts h2 and h3 headings with stable slugs", () => {
    const headings = extractHelpMarkdownHeadings(`## First section\n\n### Nested topic\n\n## Second section`);

    expect(headings).toEqual([
      { level: 2, id: "first-section", title: "First section" },
      { level: 3, id: "nested-topic", title: "Nested topic" },
      { level: 2, id: "second-section", title: "Second section" },
    ]);
  });

  it("uses explicit anchors and strips them from visible titles", () => {
    const headings = extractHelpMarkdownHeadings(`## Workforce SSO {#workforce-sso}\n\n### SAML claim-mapping reference {#saml-claim-mapping-reference}`);

    expect(headings).toEqual([
      { level: 2, id: "workforce-sso", title: "Workforce SSO" },
      { level: 3, id: "saml-claim-mapping-reference", title: "SAML claim-mapping reference" },
    ]);
  });
});
