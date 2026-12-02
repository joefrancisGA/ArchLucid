import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { DownloadManifestButton } from "@/components/DownloadManifestButton";

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: vi.fn(() => false),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "archlucid" }),
}));

vi.mock("@/hooks/use-latest-snapshot-capture-partial", () => ({
  useLatestSnapshotCaptureIsPartial: () => false,
}));


vi.mock("@/lib/manifest-json-fetch", () => ({
  fetchManifestJsonText: vi.fn(),
  manifestJsonDownloadFileName: vi.fn((runId: string) => `${runId}-manifest.json`),
}));

import { fetchManifestJsonText } from "@/lib/manifest-json-fetch";

describe("DownloadManifestButton", () => {
  it("downloads manifest JSON with a run-scoped file name", async () => {
    vi.mocked(fetchManifestJsonText).mockResolvedValue('{"manifestId":"m-1","decisions":[]}');

    const createObjectUrl = vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:mock");
    const revokeObjectUrl = vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});

    const originalCreateElement = document.createElement.bind(document);
    const anchor = originalCreateElement("a");
    const clickSpy = vi.spyOn(anchor, "click").mockImplementation(() => {});
    const createElement = vi.spyOn(document, "createElement").mockImplementation((tagName, options) => {
      if (tagName === "a") return anchor;
      return originalCreateElement(tagName, options);
    });

    render(<DownloadManifestButton runId="run-abc-123" manifestVersion="manifest-1" />);

    fireEvent.click(screen.getByTestId("download-manifest-json-button"));

    await waitFor(() => {
      expect(fetchManifestJsonText).toHaveBeenCalledWith("run-abc-123");
    });

    expect(anchor.download).toBe("run-abc-123-manifest.json");
    expect(clickSpy).toHaveBeenCalledTimes(1);
    expect(createObjectUrl).toHaveBeenCalledTimes(1);
    const blobArg = createObjectUrl.mock.calls[0]?.[0];
    expect(blobArg).toBeInstanceOf(Blob);

    if (blobArg instanceof Blob) {
      const blobText = await blobArg.text();
      expect(blobText).toContain('"_careerExportHonesty"');
      expect(blobText).toContain('"manifestId": "m-1"');
    }

    expect(revokeObjectUrl).toHaveBeenCalledWith("blob:mock");

    createElement.mockRestore();
    createObjectUrl.mockRestore();
    revokeObjectUrl.mockRestore();
  });

  it("names seal when the review record is unsealed", () => {
    render(<DownloadManifestButton runId="run-abc-123" />);

    expect(screen.getByTestId("download-manifest-json-button")).toBeDisabled();
    expect(screen.getByTestId("run-detail-deliverables-blocked-prerequisite-download-manifest-json")).toBeInTheDocument();
    expect(screen.getByTestId("download-manifest-json-unsealed-not-load-failure")).toBeInTheDocument();
  });

  it("surfaces API failures", async () => {
    vi.mocked(fetchManifestJsonText).mockRejectedValue(new Error("Review not found"));

    render(<DownloadManifestButton runId="missing-run" manifestVersion="manifest-missing" />);

    fireEvent.click(screen.getByTestId("download-manifest-json-button"));

    expect(await screen.findByTestId("download-manifest-json-error")).toHaveTextContent("Review not found");
  });
});
