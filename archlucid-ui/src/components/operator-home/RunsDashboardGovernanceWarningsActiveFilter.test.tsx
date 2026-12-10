import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunsDashboardGovernanceWarningsActiveFilter } from "@/components/operator-home/RunsDashboardGovernanceWarningsActiveFilter";
import { formatOperatorHomeApprovalCheckWarningActiveFilterLine } from "@/lib/operator/operator-home-approval-check-warning-copy";

describe("RunsDashboardGovernanceWarningsActiveFilter", () => {
  it("renders a clear affordance when approval warnings filter is active", () => {
    const onClear = vi.fn();

    render(<RunsDashboardGovernanceWarningsActiveFilter visible={true} onClear={onClear} />);

    const banner = screen.getByTestId("runs-dashboard-governance-warnings-active-filter");

    expect(banner).toHaveAttribute("role", "status");
    expect(banner).toHaveTextContent(formatOperatorHomeApprovalCheckWarningActiveFilterLine());
    fireEvent.click(screen.getByRole("button", { name: "Clear" }));
    expect(onClear).toHaveBeenCalledTimes(1);
  });

  it("renders nothing when the filter is inactive", () => {
    render(<RunsDashboardGovernanceWarningsActiveFilter visible={false} onClear={vi.fn()} />);

    expect(screen.queryByTestId("runs-dashboard-governance-warnings-active-filter")).toBeNull();
  });
});
