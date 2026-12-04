import { beforeEach, describe, expect, it } from "vitest";

import {
  RUN_DETAIL_CAPTURED_EVIDENCE_FILE_NAME_NOT_STORED_COPY,
  deriveCapturedEvidenceFromArtifacts,
  deriveCapturedEvidenceFromCatalog,
  mergeCapturedEvidenceUploadOutcomes,
  readPersistedCapturedEvidenceInventory,
  reconcileCapturedEvidenceInventory,
  writePersistedCapturedEvidenceInventory,
} from "@/lib/runs/run-detail-create-home-captured-evidence";

describe("run-detail-create-home-captured-evidence", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
  });

  it("derives captured rows from run artifacts", () => {
    const items = deriveCapturedEvidenceFromArtifacts([
      { artifactId: "art-2", name: "inventory.zip", createdUtc: "2026-08-12T10:00:00Z" },
      { artifactId: "art-1", name: "architecture-brief.md", createdUtc: "2026-08-12T09:00:00Z" },
    ]);

    expect(items).toHaveLength(2);
    expect(items[0]?.fileName).toBe("architecture-brief.md");
    expect(items[1]?.fileName).toBe("inventory.zip");
  });

  it("merges successful upload outcomes into captured inventory", () => {
    const merged = mergeCapturedEvidenceUploadOutcomes(
      deriveCapturedEvidenceFromArtifacts([
        { artifactId: "art-1", name: "brief.md", createdUtc: "2026-08-12T09:00:00Z" },
      ]),
      [
        { fileName: "diagram.png", status: "uploaded" },
        { fileName: "empty.txt", status: "failed", reason: "Empty file" },
      ],
      "2026-08-12T11:00:00Z",
    );

    expect(merged.map((item) => item.fileName)).toEqual(["brief.md", "diagram.png"]);
  });

  it("does not invent uploaded time when catalog createdUtc is missing", () => {
    const items = deriveCapturedEvidenceFromCatalog([
      {
        evidenceItemId: "ev-1",
        originalFileName: "diagram.png",
        createdUtc: undefined,
      },
    ]);

    expect(items[0]?.ingestedUtc).toBeNull();
  });

  it("labels whitespace-only upload file names as not stored", () => {
    const merged = mergeCapturedEvidenceUploadOutcomes([], [{ fileName: "   ", status: "uploaded" }], "2026-08-12T11:00:00Z");

    expect(merged[0]?.fileName).toBe(RUN_DETAIL_CAPTURED_EVIDENCE_FILE_NAME_NOT_STORED_COPY);
  });

  it("labels blank artifact and catalog file names", () => {
    expect(
      deriveCapturedEvidenceFromArtifacts([
        { artifactId: "art-1", name: "", createdUtc: "2026-08-12T09:00:00Z" },
      ])[0]?.fileName,
    ).toBe(RUN_DETAIL_CAPTURED_EVIDENCE_FILE_NAME_NOT_STORED_COPY);
    expect(
      deriveCapturedEvidenceFromCatalog([
        { evidenceItemId: "ev-1", originalFileName: "", createdUtc: "2026-08-12T11:00:00Z" },
      ])[0]?.fileName,
    ).toBe(RUN_DETAIL_CAPTURED_EVIDENCE_FILE_NAME_NOT_STORED_COPY);
  });

  it("derives catalog rows with createdUtc and evidence ids", () => {
    const items = deriveCapturedEvidenceFromCatalog([
      {
        evidenceItemId: "ev-1",
        originalFileName: "diagram.png",
        createdUtc: "2026-08-12T11:00:00Z",
        contentType: "image/png",
      },
    ]);

    expect(items).toEqual([
      {
        key: "ev-1",
        fileName: "diagram.png",
        ingestedUtc: "2026-08-12T11:00:00Z",
        evidenceItemId: "ev-1",
        contentType: "image/png",
      },
    ]);
  });

  it("ignores session-only rows when catalog is authoritative", () => {
    const reconciled = reconcileCapturedEvidenceInventory(
      [
        {
          key: "ev-1",
          fileName: "diagram.png",
          ingestedUtc: "2026-08-12T11:00:00Z",
          evidenceItemId: "ev-1",
        },
      ],
      [
        {
          key: "session-only",
          fileName: "stale-brief.md",
          ingestedUtc: "2026-08-12T09:00:00Z",
        },
      ],
      { catalogAuthoritative: true },
    );

    expect(reconciled.map((item) => item.fileName)).toEqual(["diagram.png"]);
  });

  it("persists captured inventory in session storage for the run", () => {
    const items = [
      {
        key: "upload:diagram.png",
        fileName: "diagram.png",
        ingestedUtc: "2026-08-12T11:00:00Z",
      },
    ];

    writePersistedCapturedEvidenceInventory("run-1", items);

    expect(readPersistedCapturedEvidenceInventory("run-1")).toEqual(items);
    expect(readPersistedCapturedEvidenceInventory("run-2")).toEqual([]);
  });

  it("keeps case-different upload file names as separate rows (P-19)", () => {
    const merged = mergeCapturedEvidenceUploadOutcomes(
      [],
      [
        { fileName: "Brief.md", status: "uploaded" },
        { fileName: "brief.md", status: "uploaded" },
      ],
      "2026-08-12T11:00:00Z",
    );

    expect(merged.map((item) => item.fileName)).toEqual(["Brief.md", "brief.md"]);
  });
  it("adds catalog entries from a partial ZIP without crediting the remaining input or conflating equal names", () => {
    const duplicateName = "same.txt";
    const merged = mergeCapturedEvidenceUploadOutcomes(
      [],
      [
        {
          fileName: "bundle.zip",
          status: "partial",
          evidenceItems: [
            { evidenceItemId: "zip-a", fileName: duplicateName },
            { evidenceItemId: "zip-b", fileName: duplicateName },
          ],
        },
        { fileName: "later.txt", status: "notAttempted", evidenceItems: [] },
      ],
      null,
      ["zip-a", "zip-b"],
    );

    const catalog = deriveCapturedEvidenceFromCatalog([
      { evidenceItemId: "zip-a", originalFileName: duplicateName },
      { evidenceItemId: "zip-b", originalFileName: duplicateName },
    ]);
    expect(merged.map((item) => [item.evidenceItemId, item.fileName])).toEqual([
      ["zip-a", duplicateName], ["zip-b", duplicateName],
    ]);
    expect(reconcileCapturedEvidenceInventory(catalog, merged, { catalogAuthoritative: true }))
      .toEqual(catalog);
  });

});
