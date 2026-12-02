import { render, screen } from "@testing-library/react";
import { expect, it } from "vitest";

import { GOVERNANCE_OVERVIEW_BLOCKING_FINDINGS_BREAKDOWN_HEADING } from "@/lib/governance/governance-overview-copy";
import { GovernanceOverviewSummaryMetricCard } from "./GovernanceOverviewSummaryMetricCard";

it("makes the breakdown disclosure independent of the findings queue link", () => {
  render(
    <GovernanceOverviewSummaryMetricCard
      label="Blocking findings"
      definition="Items requiring attention"
      value={4}
      href="/governance/findings"
      destinationLabel="findings queue"
      breakdown={{ unownedHighSeverityFindings: 2, staleFindings: 1, findingsAwaitingEvidence: 1 }}
    />,
  );

  const link = screen.getByRole("link", { name: /blocking findings: 4/i });
  expect(link).toHaveAttribute("href", "/governance/findings");
  const summary = screen.getByText(GOVERNANCE_OVERVIEW_BLOCKING_FINDINGS_BREAKDOWN_HEADING);
  expect(summary.closest("details")).toBeInTheDocument();
  expect(summary.closest("a")).toBeNull();
});
