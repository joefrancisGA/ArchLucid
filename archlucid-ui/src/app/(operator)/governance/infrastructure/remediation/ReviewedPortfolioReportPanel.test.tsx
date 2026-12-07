import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ReviewedPortfolioReportPanel } from "./ReviewedPortfolioReportPanel";

const controls = vi.hoisted(() => ({
  read: vi.fn(),
  scope: { tenantId: "t", workspaceId: "w", projectId: "p" },
}));

vi.mock("@/lib/proxy-json-client", () => ({ proxyJsonGet: controls.read }));
vi.mock("@/hooks/use-operator-scope-query-key", () => ({ useOperatorScopeQueryKey: () => controls.scope }));

describe("reviewed portfolio workbench panel", () => {
  beforeEach(() => {
    controls.scope = { tenantId: "t", workspaceId: "w", projectId: "p" };
    controls.read.mockReset();
  });

  it("loads the advisory report on demand and isolates its document", async () => {
    const reportHtml = "<main>Recommended for review: A. B needs disruption evidence.</main>";
    controls.read.mockResolvedValue({ reportHtml });
    render(<ReviewedPortfolioReportPanel />);
    expect(controls.read).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Load portfolio report" }));
    const report = await screen.findByTitle("Advisory portfolio report");
    expect(report.getAttribute("srcdoc")).toBe(reportHtml);
    expect(report.getAttribute("sandbox")).toBe("");
    expect(controls.read).toHaveBeenCalledWith(
      "/api/proxy/v1/infra-evidence/remediation-factory/summary?view=reviewed-portfolio",
      expect.objectContaining({ cache: "no-store" }),
    );
  });

  it("aborts and hides a late report from the previous project", async () => {
    let respond: (value: unknown) => void = () => undefined;
    controls.read.mockImplementationOnce(() => new Promise((resolve) => { respond = resolve; }));
    const { rerender } = render(<ReviewedPortfolioReportPanel />);
    fireEvent.click(screen.getByRole("button", { name: "Load portfolio report" }));
    const signal = controls.read.mock.calls[0][1].signal as AbortSignal;

    controls.scope = { ...controls.scope, projectId: "other" };
    rerender(<ReviewedPortfolioReportPanel />);
    expect(signal.aborted).toBe(true);
    await act(async () => { respond({ reportHtml: "old project" }); });
    expect(screen.queryByTitle("Advisory portfolio report")).toBeNull();

    controls.read.mockResolvedValueOnce({ reportHtml: null });
    fireEvent.click(screen.getByRole("button", { name: "Load portfolio report" }));
    await waitFor(() => expect(screen.getByRole("status").textContent).toContain("No current reviewed portfolio"));
    expect(screen.queryByTitle("Advisory portfolio report")).toBeNull();
  });
});
