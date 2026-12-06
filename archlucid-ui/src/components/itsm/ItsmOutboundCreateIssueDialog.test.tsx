import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi, beforeEach } from "vitest";

import { ItsmOutboundCreateIssueDialog } from "@/components/itsm/ItsmOutboundCreateIssueDialog";

const listItsmFindingCorrelations = vi.fn();
const createItsmOutboundIssue = vi.fn();
const useItsmNativeCreateEnabled = vi.fn(() => true);
const showSuccess = vi.fn();

vi.mock("@/lib/api/itsm-outbound-api", () => ({
  listItsmFindingCorrelations: (...args: unknown[]) => listItsmFindingCorrelations(...args),
  createItsmOutboundIssue: (...args: unknown[]) => createItsmOutboundIssue(...args),
}));

vi.mock("@/lib/use-itsm-native-create-enabled", () => ({
  useItsmNativeCreateEnabled: () => useItsmNativeCreateEnabled(),
}));

vi.mock("@/lib/toast", () => ({
  showSuccess: (...args: unknown[]) => showSuccess(...args),
}));

describe("ItsmOutboundCreateIssueDialog", () => {
  beforeEach(() => {
    listItsmFindingCorrelations.mockReset();
    createItsmOutboundIssue.mockReset();
    useItsmNativeCreateEnabled.mockReset();
    showSuccess.mockReset();
    useItsmNativeCreateEnabled.mockReturnValue(true);
    listItsmFindingCorrelations.mockResolvedValue({ correlations: [] });
  });

  it("does not show correlations from a previously selected finding when its request finishes last", async () => {
    let resolvePrevious!: (payload: { correlations: { provider: string; externalKey: string }[] }) => void;
    listItsmFindingCorrelations.mockImplementation((findingId: string) => findingId === "finding-old"
      ? new Promise((resolve) => { resolvePrevious = resolve; })
      : Promise.resolve({ correlations: [{ provider: "Azure Boards", externalKey: "CURRENT-37" }] }));
    const { rerender } = render(<ItsmOutboundCreateIssueDialog findingId="finding-old" />);
    rerender(<ItsmOutboundCreateIssueDialog findingId="finding-current" />);
    fireEvent.click(screen.getByTestId("itsm-create-issue-open"));
    expect(await screen.findByText("CURRENT-37")).toBeInTheDocument();

    await act(async () => resolvePrevious({ correlations: [{ provider: "Jira", externalKey: "PRIOR-12" }] }));
    expect(screen.queryByText("PRIOR-12")).not.toBeInTheDocument();
    expect(screen.getByText("CURRENT-37")).toBeInTheDocument();
    expect(createItsmOutboundIssue).not.toHaveBeenCalled();
  });

  it("does not close or relabel the new finding's dialog when a prior create completes", async () => {
    let resolveCreate!: (created: { provider: string; externalKey: string }) => void;
    createItsmOutboundIssue.mockReturnValue(new Promise((resolve) => { resolveCreate = resolve; }));
    const { rerender } = render(<ItsmOutboundCreateIssueDialog findingId="finding-old" />);
    fireEvent.click(screen.getByTestId("itsm-create-issue-open"));
    await waitFor(() => expect(screen.getByTestId("itsm-create-issue-submit")).toBeEnabled());
    fireEvent.click(screen.getByTestId("itsm-create-issue-submit"));
    expect(createItsmOutboundIssue).toHaveBeenCalledExactlyOnceWith("finding-old", "Jira");

    rerender(<ItsmOutboundCreateIssueDialog findingId="finding-current" />);
    fireEvent.click(screen.getByTestId("itsm-create-issue-open"));
    expect(screen.getByTestId("itsm-create-issue-draft-context")).toHaveTextContent("finding-current");

    await act(async () => resolveCreate({ provider: "Jira", externalKey: "PRIOR-12" }));
    expect(screen.getByTestId("itsm-create-issue-dialog")).toBeInTheDocument();
    expect(showSuccess).not.toHaveBeenCalled();
    expect(createItsmOutboundIssue).toHaveBeenCalledTimes(1);
  });

  it("renders nothing when native ITSM create is disabled", () => {
    useItsmNativeCreateEnabled.mockReturnValue(false);

    const { container } = render(<ItsmOutboundCreateIssueDialog findingId="finding-001" />);

    expect(container).toBeEmptyDOMElement();
  });

  it("opens a provider modal and creates a linked issue", async () => {
    createItsmOutboundIssue.mockResolvedValue({
      provider: "ServiceNow",
      externalKey: "INC0012345",
    });

    render(<ItsmOutboundCreateIssueDialog findingId="finding-001" prominent />);

    await waitFor(() => {
      expect(listItsmFindingCorrelations).toHaveBeenCalledWith("finding-001");
    });

    fireEvent.click(screen.getByTestId("itsm-create-issue-open"));
    expect(screen.getByTestId("itsm-create-issue-dialog")).toBeInTheDocument();

    fireEvent.click(screen.getByTestId("itsm-create-provider-select"));
    fireEvent.click(await screen.findByText("ServiceNow"));

    fireEvent.click(screen.getByTestId("itsm-create-issue-submit"));

    await waitFor(() => {
      expect(createItsmOutboundIssue).toHaveBeenCalledWith("finding-001", "ServiceNow");
    });

    expect(showSuccess).toHaveBeenCalledWith("ServiceNow issue created: INC0012345");
  });
});
