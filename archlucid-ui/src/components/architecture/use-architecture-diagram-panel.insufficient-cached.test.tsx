import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import { appendArchitectureDiagramVersion } from "@/lib/architecture/architecture-diagram-storage";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-insufficient-cache",
  useSearchParams: () => new URLSearchParams(""),
}));

vi.mock("@/lib/use-document-dark-mode", () => ({
  useDocumentDarkMode: () => false,
}));

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: vi.fn(),
  readWindowLocationSearch: () => "",
}));

vi.mock("@/lib/architecture/architecture-diagram-generate", () => ({
  generateArchitectureDiagramAsync: (...args: unknown[]) => generateArchitectureDiagramAsyncMock(...args),
}));

describe("useArchitectureDiagramPanel insufficient generation with cached versions", () => {
  beforeEach(() => {
    window.localStorage.clear();
    appendArchitectureDiagramVersion({
      runId: "run-insufficient-cache",
      contentFingerprint: "fp-user-edit",
      mermaidSource: 'flowchart TB\n  cached["CachedEdit"]',
      source: "user-edit",
      label: "Edited diagram",
    });

    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: false, missingCategories: ["data-flows"] },
      model: null,
      mermaidSource: null,
      textAlternative: "Diagram not generated.",
      contentFingerprint: "fp-insufficient",
    });
  });

  it("keeps a device-local mermaid when generation is insufficient", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({
        runId: "run-insufficient-cache",
        architectureName: "Retail API",
        sourceText: "Too brief",
        userAssertions: null,
        canEdit: true,
      }),
    );

    await waitFor(() => expect(result.current.phase).toBe("insufficient"));
    expect(result.current.mermaidSource).toContain("CachedEdit");
    expect(result.current.versionsCount).toBeGreaterThan(0);
    expect(result.current.inferredReviewLocked).toBe(true);
  });
});
