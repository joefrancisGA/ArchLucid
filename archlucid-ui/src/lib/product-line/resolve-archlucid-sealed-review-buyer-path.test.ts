import { readFileSync } from "node:fs";

import { describe, expect, it } from "vitest";

import { FIRST_ARCHITECTURE_REVIEW_HELP_PATH } from "@/lib/first-architecture-review-help-route";

import { resolveArchLucidSealedReviewBuyerPath } from "./resolve-archlucid-sealed-review-buyer-path";

describe("sealed review buyer path", () => {
  it("links finalize guidance to a rendered heading in the canonical first-review guide", () => {
    const guidance = resolveArchLucidSealedReviewBuyerPath().links.find((link) => link.label === "Finalize discipline");
    expect(guidance).toBeDefined();
    const destination = new URL(guidance!.href, "https://example.invalid");
    expect(destination.pathname).toBe(FIRST_ARCHITECTURE_REVIEW_HELP_PATH);

    const guide = readFileSync(
      new URL("../../app/(operator)/help/_sections/HelpCorePilotGuideView.tsx", import.meta.url),
      "utf8",
    );
    const heading = guide.match(/<HelpSectionHeading id="([^"]+)">Run the first review<\/HelpSectionHeading>/);
    expect(heading?.[1]).toBeTruthy();
    expect(destination.hash).toBe(`#${heading?.[1]}`);
  });
});
