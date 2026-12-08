import { describe, expect, it } from "vitest";

import {
  formatAiDeclaredInfluenceEvidenceReference,
  tryParseAiDeclaredInfluenceEvidenceReference,
} from "@/lib/product-line/ai-declared-influence-evidence-reference";

describe("ai-declared-influence-evidence-reference", () => {
  it("formats and parses source labels", () => {
    const reference = formatAiDeclaredInfluenceEvidenceReference("Public Web Corpus");

    expect(tryParseAiDeclaredInfluenceEvidenceReference(reference)).toBe("Public Web Corpus");
  });

  it("returns null for unrelated evidence references", () => {
    expect(tryParseAiDeclaredInfluenceEvidenceReference("ticket-42")).toBeNull();
  });
});