import { describe, expect, it, vi } from "vitest";
import { strToU8, zipSync } from "fflate";

import { uploadTier1InventoryPackage } from "@/lib/upload-tier1-inventory-package";
import { postBulkEvidenceMultipartWithProgress } from "@/lib/bulk-evidence-upload-client";
import { uploadWizardPendingDocumentEvidence, uploadWizardPendingInventoryEvidence } from "@/lib/wizard-pending-evidence-upload";

vi.mock("@/lib/bulk-evidence-upload-client", () => ({
  postBulkEvidenceMultipartWithProgress: vi.fn(),
}));

function buildAwsInventoryZipFile(): File {
  const bytes = zipSync({
    "manifest.json": strToU8(
      JSON.stringify({
        schemaVersion: 1,
        scriptVersion: "0.1.0",
        collectionTimestamp: "2026-05-17T12:00:00.000Z",
        accountId: "123456789012",
        scope: "us-east-1",
      }),
    ),
    "resources.json": strToU8(JSON.stringify([])),
  });

  return new File([bytes], "archlucid-aws-package.zip", { type: "application/zip" });
}

describe("uploadWizardPendingInventoryEvidence (TB-2246)", () => {
  it("posts Aws inventory ZIPs to the Aws extractor upload endpoint", async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ packageId: "aws-pkg-1" }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      }),
    );
    vi.stubGlobal("fetch", fetchMock);

    const file = buildAwsInventoryZipFile();
    const result = await uploadWizardPendingInventoryEvidence("run-1", "aws", file);

    expect(result.ok).toBe(true);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(String(fetchMock.mock.calls[0]?.[0])).toContain("/api/proxy/v1/extractor/aws/upload");
    expect(String(fetchMock.mock.calls[0]?.[0])).toContain("runId=run-1");

    vi.unstubAllGlobals();
  });
});

describe("uploadTier1InventoryPackage", () => {
  it("posts Gcp inventory ZIPs to the Gcp extractor upload endpoint", async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ packageId: "gcp-pkg-1" }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      }),
    );
    vi.stubGlobal("fetch", fetchMock);

    const bytes = zipSync({
      "manifest.json": strToU8(
        JSON.stringify({
          schemaVersion: 1,
          scriptVersion: "0.1.0",
          collectionTimestamp: "2026-05-17T12:00:00.000Z",
          projectId: "demo-project",
        }),
      ),
      "resources.json": strToU8(JSON.stringify([])),
    });
    const file = new File([bytes], "archlucid-gcp-package.zip", { type: "application/zip" });

    const result = await uploadTier1InventoryPackage("gcp", file, { runId: "run-2" });

    expect(result.ok).toBe(true);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(String(fetchMock.mock.calls[0]?.[0])).toContain("/api/proxy/v1/extractor/gcp/upload");
    expect(String(fetchMock.mock.calls[0]?.[0])).toContain("runId=run-2");

    vi.unstubAllGlobals();
  });
});

describe("uploadWizardPendingDocumentEvidence", () => {
  it("reports a partial archive and keeps only untouched inputs eligible for retry", async () => {
    const archive = new File(["archive"], "archive.zip");
    const later = new File(["doc"], "later.txt");
    vi.mocked(postBulkEvidenceMultipartWithProgress).mockResolvedValueOnce({
      status: 400,
      bodyText: JSON.stringify({ fileOutcomes: [
        { fileIndex: 0, status: "partial", evidenceItems: [{ evidenceItemId: "entry", fileName: "a.txt" }] },
        { fileIndex: 1, status: "notAttempted", evidenceItems: [] },
      ] }),
    });

    const result = await uploadWizardPendingDocumentEvidence("review", [archive, later]);
    expect(result).toMatchObject({ ok: false, retryableFiles: [later] });
  });
});
