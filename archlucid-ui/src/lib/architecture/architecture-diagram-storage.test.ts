import { describe, expect, it, beforeEach } from "vitest";

import {
  appendArchitectureDiagramVersion,
  getActiveArchitectureDiagramVersion,
  readArchitectureDiagramCache,
  shouldRegenerateArchitectureDiagram,
} from "@/lib/architecture/architecture-diagram-storage";

describe("architecture diagram storage", () => {
  beforeEach(() => {
    window.localStorage.clear();
  });

  it("reads diagram cache when the persisted record was saved with a padded run id", () => {
    const result = appendArchitectureDiagramVersion({
      runId: "  run-padded  ",
      contentFingerprint: "fp-padded",
      mermaidSource: "flowchart TB\n  a[\"A\"]",
      source: "generated",
      label: "Generated diagram",
    });

    expect(result.record.runId).toBe("run-padded");

    const cache = readArchitectureDiagramCache("run-padded");

    expect(cache).not.toBeNull();
    expect(cache?.runId).toBe("run-padded");
    expect(cache?.versions).toHaveLength(1);
  });

  it("normalizes legacy padded content fingerprints when reading device-local cache", () => {
    const record = {
      runId: "run-legacy",
      contentFingerprint: "  fp-legacy  ",
      activeVersionId: "v1",
      versions: [
        {
          versionId: "v1",
          savedAtUtc: "2026-01-01T00:00:00.000Z",
          source: "generated",
          mermaidSource: "flowchart TB\n  a[\"A\"]",
          contentFingerprint: "  fp-legacy  ",
          label: "Generated diagram",
        },
      ],
      nodeOverrides: [],
      edgeOverrides: [],
    };

    window.localStorage.setItem(
      "archlucid_architecture_diagram_v1_run-legacy",
      JSON.stringify(record),
    );

    const cache = readArchitectureDiagramCache("run-legacy");

    expect(cache?.contentFingerprint).toBe("fp-legacy");
    expect(cache?.versions[0]?.contentFingerprint).toBe("fp-legacy");
    expect(shouldRegenerateArchitectureDiagram(cache, "fp-legacy", false)).toBe(false);
  });

  it("skips regeneration when the stored content fingerprint differs only by padding", () => {
    const result = appendArchitectureDiagramVersion({
      runId: "run-fp",
      contentFingerprint: "  fp-1  ",
      mermaidSource: "flowchart TB\n  a[\"A\"]",
      source: "generated",
      label: "Generated diagram",
    });

    expect(shouldRegenerateArchitectureDiagram(result.record, "fp-1", false)).toBe(false);
  });

  it("caches generated versions and skips regeneration for the same fingerprint", () => {
    const result = appendArchitectureDiagramVersion({
      runId: "run-1",
      contentFingerprint: "fp-1",
      mermaidSource: "flowchart TB\n  a[\"A\"]",
      source: "generated",
      label: "Generated diagram",
    });

    const cache = result.record;

    expect(cache?.versions).toHaveLength(1);
    expect(shouldRegenerateArchitectureDiagram(cache, "fp-1", false)).toBe(false);
    expect(shouldRegenerateArchitectureDiagram(cache, "fp-2", false)).toBe(true);
    expect(result.writeFailed).toBe(false);
  });

  it("stores user-edited diagram versions", () => {
    appendArchitectureDiagramVersion({
      runId: "run-2",
      contentFingerprint: "fp-1",
      mermaidSource: "flowchart TB\n  a[\"A\"]",
      source: "generated",
      label: "Generated diagram",
    });
    const edited = appendArchitectureDiagramVersion({
      runId: "run-2",
      contentFingerprint: "fp-1",
      mermaidSource: "flowchart TB\n  a[\"A\"] --> b[\"B\"]",
      source: "user-edit",
      label: "Edited diagram",
    });

    const cache = edited.record;

    expect(cache?.versions).toHaveLength(2);
    expect(cache?.versions[1]?.source).toBe("user-edit");
  });

  it("ignores valid JSON cache records with an invalid shape", () => {
    window.localStorage.setItem(
      "archlucid_architecture_diagram_v1_run-corrupt",
      JSON.stringify({ runId: "run-corrupt" }),
    );

    const cache = readArchitectureDiagramCache("run-corrupt");

    expect(() => getActiveArchitectureDiagramVersion(cache)).not.toThrow();
    expect(getActiveArchitectureDiagramVersion(cache)).toBeNull();
  });

  it("treats padded content fingerprints as equal for regeneration decisions", () => {
    const result = appendArchitectureDiagramVersion({
      runId: "run-padding",
      contentFingerprint: " fp-1 ",
      mermaidSource: "flowchart TB\n  a[\"A\"]",
      source: "generated",
      label: "Generated diagram",
    });

    expect(shouldRegenerateArchitectureDiagram(result.record, "fp-1", false)).toBe(false);
    expect(shouldRegenerateArchitectureDiagram(result.record, "  fp-1", false)).toBe(false);
  });

  it("does not spuriously regenerate when legacy cache used whitespace-only fingerprints", () => {
    const record = {
      runId: "run-empty-fp",
      contentFingerprint: "   ",
      activeVersionId: "v1",
      versions: [
        {
          versionId: "v1",
          savedAtUtc: "2026-01-01T00:00:00.000Z",
          source: "generated",
          mermaidSource: "flowchart TB\n  a[\"A\"]",
          contentFingerprint: "   ",
          label: "Generated diagram",
        },
      ],
      nodeOverrides: [],
      edgeOverrides: [],
    };

    window.localStorage.setItem(
      "archlucid_architecture_diagram_v1_run-empty-fp",
      JSON.stringify(record),
    );

    const cache = readArchitectureDiagramCache("run-empty-fp");

    expect(cache?.contentFingerprint).toBe("");
    expect(shouldRegenerateArchitectureDiagram(cache, "", false)).toBe(false);
    expect(shouldRegenerateArchitectureDiagram(cache, "   ", false)).toBe(false);
  });
});
