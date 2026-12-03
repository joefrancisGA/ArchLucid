import { describe, expect, it } from "vitest";

import {
  collectEvidenceRefSnippets,
  countStoredEvidenceRefSnippets,
  formatFindingEvidenceRefSnippetsHeading,
  normalizeEvidenceRefSnippet,
} from "./finding-evidence-ref-snippet";

describe("finding-evidence-ref-snippet preview-cap batch", () => {
  // Keep these aligned with the preview-cap behavior in `normalizeEvidenceRefSnippet`.
  const EVIDENCE_PREVIEW_CAP_CHARS = 240;
  // Supplementary characters (e.g. 🚀) are encoded as a UTF-16 surrogate pair (2 code units).
  const SUPPLEMENTARY_CHAR_UTF16_CODE_UNITS = 2;

  it("does not split a supplementary character at the evidence preview boundary", () => {
    // Boundary case: prefix + one supplementary character should land exactly on the preview cap
    // without splitting the surrogate pair.
    const prefixLength = EVIDENCE_PREVIEW_CAP_CHARS - SUPPLEMENTARY_CHAR_UTF16_CODE_UNITS;

    const prefix = "界".repeat(prefixLength);
    const snippet = normalizeEvidenceRefSnippet(`evidence://${prefix}🚀 trailing evidence`);

    expect(snippet).toBe(`${prefix}… (Full evidence ref was stored; only a preview is shown.)`);
  });

  it("adds continuation honesty when snippet exceeds 240 characters", () => {
    const long = "x".repeat(300);
    const snippet = normalizeEvidenceRefSnippet(long);

    expect(snippet).toContain("Full evidence ref was stored");
  });

  it("formats partial list heading when wire refs exceed display limit", () => {
    const raw = ["a", "b", "c", "d"];
    const displayed = collectEvidenceRefSnippets(raw, 3);

    expect(displayed).toHaveLength(3);
    expect(formatFindingEvidenceRefSnippetsHeading(displayed, countStoredEvidenceRefSnippets(raw))).toBe(
      "Source evidence (showing 3 of 4 stored refs)",
    );
  });
});
