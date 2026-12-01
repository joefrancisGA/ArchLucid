import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, expect, it, vi } from "vitest";

import { FreeArchitectureDiagramView } from "./FreeArchitectureDiagramView";

const { fetchDiagram } = vi.hoisted(() => ({ fetchDiagram: vi.fn() }));
vi.mock("./public-ip-assessment-api", () => ({ fetchFreeArchitectureDiagram: fetchDiagram }));
vi.mock("next/dynamic", () => ({
  default: () => function Viewer({ mermaidSource }: { mermaidSource: string }) {
    return <pre aria-label="Diagram source">{mermaidSource}</pre>;
  },
}));
const snapshotId = "0ac0aa42-69dc-4d01-851d-7f26b1eac7f2";
const scopeKey = { tenantId: "tenant", workspaceId: "workspace", projectId: "project-a" };
function view() {
  return <FreeArchitectureDiagramView snapshotId={snapshotId} scopeKey={scopeKey} hasCaptureGaps />;
}
beforeEach(() => { fetchDiagram.mockReset(); });

it("fetches on demand and passes only the full Mermaid source to the existing viewer", async () => {
  fetchDiagram.mockResolvedValue("graph TD; Recorded-->Inventory");
  render(view());
  expect(fetchDiagram).not.toHaveBeenCalled();
  fireEvent.click(screen.getByRole("button", { name: "View full architecture diagram" }));
  expect(await screen.findByLabelText("Diagram source")).toHaveTextContent("Recorded-->Inventory");
  expect(fetchDiagram).toHaveBeenCalledWith(snapshotId, expect.any(AbortSignal));
  expect(screen.getByText(/This snapshot has capture gaps/)).toBeInTheDocument();
  expect(screen.getByRole("button", { name: "Hide full architecture diagram" })).toHaveAttribute("aria-expanded", "true");
});

it("cancels a pending read when the view is hidden", async () => {
  fetchDiagram.mockReturnValue(new Promise(() => {}));
  render(view());
  fireEvent.click(screen.getByRole("button", { name: "View full architecture diagram" }));
  await waitFor(() => expect(fetchDiagram).toHaveBeenCalledTimes(1));
  const signal = fetchDiagram.mock.calls[0]![1] as AbortSignal;
  fireEvent.click(screen.getByRole("button", { name: "Hide full architecture diagram" }));
  expect(signal.aborted).toBe(true);
  expect(screen.queryByRole("status")).not.toBeInTheDocument();
});

it("hides upstream diagnostics and allows a failed read to be retried", async () => {
  fetchDiagram.mockRejectedValueOnce(new Error("secret upstream detail"))
    .mockResolvedValueOnce("graph TD; Recovered-->Inventory");
  render(view());
  fireEvent.click(screen.getByRole("button", { name: "View full architecture diagram" }));
  expect(await screen.findByRole("alert")).toHaveTextContent("unavailable for this snapshot and scope");
  expect(screen.queryByText("secret upstream detail")).not.toBeInTheDocument();
  expect(screen.queryByLabelText("Diagram source")).not.toBeInTheDocument();
  fireEvent.click(screen.getByRole("button", { name: "Retry diagram" }));
  expect(await screen.findByLabelText("Diagram source")).toHaveTextContent("Recovered-->Inventory");
});

it("does not keep a hidden diagram when reopening finds the grant revoked", async () => {
  fetchDiagram.mockResolvedValueOnce("graph TD; Old-->Inventory").mockRejectedValueOnce(new Error("Denied"));
  render(view());
  fireEvent.click(screen.getByRole("button", { name: "View full architecture diagram" }));
  await screen.findByLabelText("Diagram source");
  fireEvent.click(screen.getByRole("button", { name: "Hide full architecture diagram" }));
  fireEvent.click(screen.getByRole("button", { name: "View full architecture diagram" }));
  await screen.findByRole("alert");
  expect(screen.queryByLabelText("Diagram source")).not.toBeInTheDocument();
});
