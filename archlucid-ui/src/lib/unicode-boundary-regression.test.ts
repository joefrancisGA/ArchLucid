import { describe, expect, it, vi } from "vitest";

import { fetchArtifactContentUtf8 } from "@/lib/api/architecture-runs-artifacts";
import { wrapArchitectureDiagramLabelToWidth } from "@/lib/architecture/wrap-architecture-diagram-label";
import { formatExportPreviewShortenedText } from "@/lib/export-preview-caption-honesty";
import { formatStoredTextPreview } from "@/lib/format-stored-text-preview";
import { parseAccessRequestBody } from "@/lib/server/access-request-validation";
import { truncateForList } from "@/lib/truncate-for-list";
import { truncateMiddle } from "@/lib/truncate-middle";
import { truncateAtWordBoundary } from "@/lib/universal-intake-inference-chunks";

vi.mock("server-only", () => ({}));
vi.mock("@/lib/api/http", async (importActual) => ({
  ...(await importActual<typeof import("@/lib/api/http")>()),
  ensureOidcBearerReady: vi.fn(),
  resolveBinaryGetRequest: vi.fn().mockResolvedValue({ url: "/synthetic-artifact", headers: {} }),
}));

describe("Unicode text boundaries", () => {
  const hasIntlSegmenter = typeof Intl !== "undefined" && "Segmenter" in Intl;

  it.each(["🧪", "𠀀"])("does not show part of %s in list and stored-text previews", (character) => {
    const text = "xxxxxx" + character + "zzz";
    expect(truncateForList(text, 8)).toBe("xxxxxx…");
    expect(formatStoredTextPreview(text, 8, "fixture")).toBe("xxxxxx… (fixture)");
  });

  (hasIntlSegmenter ? it : it.skip).each(["e\u0301", "👩‍💻", "🇺🇸"])(
    "does not show part of %s in list and stored-text previews (requires Intl.Segmenter)",
    (character) => {
      const text = "xxxxxx" + character + "zzz";
      expect(truncateForList(text, 8)).toBe("xxxxxx…");
      expect(formatStoredTextPreview(text, 8, "fixture")).toBe("xxxxxx… (fixture)");
    },
  );

  it("preserves both sides of a middle truncation and the export continuation suffix", () => {
    expect(truncateMiddle("x🧪yyyy🧪x", 5)).toBe("x…x");
    expect(formatExportPreviewShortenedText("xxxxxx🧪zzzzzzzzzzzzzzzzz", "missing", 19)).toBe("xxxxxx (shortened)");
  });

  it("keeps a full character on a single diagram line", () => {
    expect(wrapArchitectureDiagramLabelToWidth("xxxxxxx🧪zzz", 60)).toEqual(["xxxxxxx", "🧪zzz"]);
  });

  it("backs off split input but keeps the request field and inference prefix limits", () => {
    const result = parseAccessRequestBody({
      name: "x".repeat(119) + "🧪z",
      workEmail: "fixture@example.test",
      company: "Example",
      roleTitle: "Architect",
      note: "x".repeat(1999) + "🧪z",
    });
    expect(result.ok && result.value.name).toBe("x".repeat(119));
    expect(result.ok && result.value.note).toBe("x".repeat(1999));
    expect(truncateAtWordBoundary("x".repeat(319) + "🧪z")).toBe("x".repeat(319));
  });

  it.each(["é", "界", "🧪"])("does not replace a UTF-8 character bisected by the artifact byte cap (%s)", async (character) => {
    const full = "a" + character + "z";
    const size = new TextEncoder().encode(full).length;
    const request = vi.spyOn(globalThis, "fetch").mockImplementation(async () => new Response(full));
    try {
      for (let cap = 2; cap < size - 1; cap++) {
        const preview = await fetchArtifactContentUtf8("fixture", "fixture", cap);
        expect(preview).toMatchObject({ text: "a", truncated: true, byteLength: size });
      }
      await expect(fetchArtifactContentUtf8("fixture", "fixture", size - 1)).resolves.toMatchObject({
        text: "a" + character, truncated: true, byteLength: size,
      });
      await expect(fetchArtifactContentUtf8("fixture", "fixture", size)).resolves.toMatchObject({
        text: full, truncated: false, byteLength: size,
      });
    } finally {
      request.mockRestore();
    }
  });
});
