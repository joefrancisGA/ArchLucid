import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ExportTerraformAdvisoryButton } from "@/components/ExportTerraformAdvisoryButton";

const { downloadMock } = vi.hoisted(() => ({
  downloadMock: vi.fn().mockResolvedValue(undefined),
}));

vi.mock("@/lib/api", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/api")>();

  return {
    ...actual,
    downloadTerraformAdvisoryExportZip: downloadMock,
  };
});

vi.mock("@/lib/first-tenant-funnel-telemetry", () => ({
  recordFirstExportOpenedOnce: vi.fn(),
}));

describe("ExportTerraformAdvisoryButton", () => {
  it("opens alert dialog and downloads after confirm", async () => {
    const runId = "6e8c4a10-2b1f-4c9a-9d3e-10b2a4f0c501";
    render(<ExportTerraformAdvisoryButton runId={runId} manifestVersion="v1" />);

    fireEvent.click(screen.getByTestId("export-terraform-advisory-button"));
    const dialog = await screen.findByRole("alertdialog");

    expect(within(dialog).getByText(/downloads a zip of comment-only advisory terraform/i)).toBeInTheDocument();

    fireEvent.click(within(dialog).getByRole("button", { name: /download zip/i }));

    await waitFor(() => expect(downloadMock).toHaveBeenCalledWith(runId));
  });

  it("closes without starting a download when the advisory export is cancelled", async () => {
    render(
      <ExportTerraformAdvisoryButton
        runId="6e8c4a10-2b1f-4c9a-9d3e-10b2a4f0c501"
        manifestVersion="v1"
      />,
    );
    fireEvent.click(screen.getByTestId("export-terraform-advisory-button"));
    const dialog = await screen.findByRole("alertdialog");

    fireEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(downloadMock).not.toHaveBeenCalled();
  });

  it("surfaces deliverablesExportBlockedReason and disables export (FND-116)", () => {
    const blocked = "Unresolved evidence conflict must be adjudicated before deliverables export.";
    render(
      <ExportTerraformAdvisoryButton
        runId="6e8c4a10-2b1f-4c9a-9d3e-10b2a4f0c501"
        manifestVersion="v1"
        deliverablesExportBlockedReason={blocked}
      />,
    );

    expect(screen.getByTestId("export-terraform-advisory-button")).toBeDisabled();
    expect(screen.getByTestId("export-terraform-advisory-blocked-reason")).toHaveTextContent(blocked);
  });
});
