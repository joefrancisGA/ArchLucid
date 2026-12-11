import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { CONSULTING_DOCX_EXPORT_PERMISSION } from "@/lib/current-principal";
import { downloadConsultingArchitectureReportDocx } from "@/lib/api/downloads-blob-trigger-reports";
import { showError } from "@/lib/toast";

vi.mock("@/lib/api/http", async (importOriginal) => ({
  ...await importOriginal<typeof import("@/lib/api/http")>(),
  ensureOidcBearerReady: vi.fn(async () => {}),
}));

vi.mock("@/lib/toast", () => ({
  showError: vi.fn(),
}));

const downloadMock = vi.hoisted(() => vi.fn());

vi.mock("@/lib/api", () => ({
  downloadConsultingArchitectureReportDocx: (runId: string) => downloadMock(runId),
}));

vi.mock("@/lib/first-tenant-funnel-telemetry", () => ({
  recordFirstExportOpenedOnce: vi.fn(),
}));

const nav = vi.hoisted(() => ({
  permissionClaimValues: [] as string[],
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({
    currentPrincipal: {
      provenance: "auth-me" as const,
      name: "Op",
      roleClaimValues: ["Operator"],
      primaryAppRole: "Operator" as const,
      maxAuthority: "ExecuteAuthority" as const,
      authorityRank: 2,
      hasEnterpriseOperatorSurfaces: true,
      hasCommittedArchitectureReview: true,
      permissionClaimValues: nav.permissionClaimValues,
    },
    callerAuthorityRank: 2,
    isAuthorityLoading: false,
  }),
}));

import { ConsultingDocxExportButton } from "./ConsultingDocxExportButton";

describe("ConsultingDocxExportButton", () => {
  it("renders nothing without export permission", () => {
    nav.permissionClaimValues = [];
    const { container } = render(<ConsultingDocxExportButton runId="r1" />);
    expect(container.firstChild).toBeNull();
  });

  it("downloads when permission is present", () => {
    nav.permissionClaimValues = [CONSULTING_DOCX_EXPORT_PERMISSION];
    downloadMock.mockResolvedValue(undefined);
    render(<ConsultingDocxExportButton runId="run-abc" manifestVersion="manifest-abc" />);
    fireEvent.click(screen.getByTestId("consulting-docx-export-button"));
    expect(downloadMock).toHaveBeenCalledWith("run-abc");
  });

  it.each([
    [{ status: 409 }, /Refresh the review and check that it is ready to export before retrying/],
    [{ status: 409, title: "Conflict", detail: "   " }, /Refresh the review and check that it is ready to export before retrying/],
    [{ status: 409, detail: "Re-seal this review before retrying." }, /Re-seal this review before retrying\./],
  ])("surfaces export recovery guidance for a 409 response %j", async (problem, expected) => {
    nav.permissionClaimValues = [CONSULTING_DOCX_EXPORT_PERMISSION];
    downloadMock.mockImplementationOnce(downloadConsultingArchitectureReportDocx);
    const fetchMock = vi.fn(async () => new Response(JSON.stringify(problem), {
      status: 409,
      headers: { "Content-Type": "application/problem+json" },
    }));
    vi.stubGlobal("fetch", fetchMock);
    try {
      render(<ConsultingDocxExportButton runId="run-abc" manifestVersion="manifest-abc" />);
      fireEvent.click(screen.getByRole("button", { name: "Export to DOCX" }));
      await waitFor(() => expect(showError).toHaveBeenCalled());
      expect(fetchMock).toHaveBeenCalledExactlyOnceWith(
        "/api/proxy/v1/architecture/review/run-abc/analysis-report/export/docx/consulting",
        expect.objectContaining({ method: "POST" }),
      );
      expect(showError).toHaveBeenCalledExactlyOnceWith(
        "Could not export consulting DOCX",
        expect.stringMatching(expected),
      );
      expect(screen.getByRole("button", { name: "Export to DOCX" })).toBeEnabled();
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
