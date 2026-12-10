import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { AUTHORITY_RANK } from "@/lib/nav-authority";

import { CoverageChecklistPanel } from "./CoverageChecklistPanel";

const access = vi.hoisted(() => ({ rank: 1, lookup: vi.fn() }));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({ callerAuthorityRank: access.rank, isAuthorityLoading: false }),
}));

vi.mock("@/lib/api/evidence-contradiction-engineering-case-link-api", async (original) => ({
  ...await original<typeof import("@/lib/api/evidence-contradiction-engineering-case-link-api")>(),
  getEvidenceContradictionEngineeringCaseLink: access.lookup,
}));

const observations = [
  { value: "true", source: "inventory", evidenceReference: "receipt-a", provenance: "ObservedFact" },
  { value: "false", source: "control-plane", evidenceReference: "receipt-b", provenance: "ObservedFact" },
];
const contradiction = {
  findingId: "scoped-finding",
  title: "Unresolved conflict",
  category: null,
  recommendation: null,
  severityValue: 2,
  contradiction: { observations, nextStep: "Compare both receipts." },
};
const impactsPath = "/v1/internal/engineering/coverage-gaps/11111111-1111-4111-8111-111111111111/impacts";

describe("CoverageChecklistPanel", () => {
  beforeEach(() => {
    access.rank = AUTHORITY_RANK.ExecuteAuthority;
    access.lookup.mockReset();
  });

  it("lists checklist coverage items", () => {
    render(
      <CoverageChecklistPanel
        items={[
          {
            findingId: "chk-1",
            title: "Add health probes",
            category: "Reliability",
            recommendation: "Configure liveness checks.",
            severityValue: 2,
          },
        ]}
      />,
    );

    expect(screen.getByTestId("coverage-checklist-panel")).toBeInTheDocument();
    expect(screen.getByTestId("coverage-checklist-item-chk-1")).toHaveTextContent("Add health probes");
    expect(screen.getByTestId("coverage-checklist-item-chk-1")).toHaveTextContent("Error");
  });

  it("labels missing severity, category, and recommendation on checklist rows", () => {
    render(
      <CoverageChecklistPanel
        items={[
          {
            findingId: "chk-2",
            title: "Checklist title was not stored.",
            category: null,
            recommendation: null,
            severityValue: null,
          },
        ]}
      />,
    );

    const row = screen.getByTestId("coverage-checklist-item-chk-2");

    expect(row).toHaveTextContent("Severity label was not stored.");
    expect(row).toHaveTextContent("Category was not stored.");
    expect(row).toHaveTextContent("Recommendation was not stored.");
  });

  it("renders nothing when empty", () => {
    const { container } = render(<CoverageChecklistPanel items={[]} />);

    expect(container).toBeEmptyDOMElement();
  });

  it("links the matched case only for an admin and drops old links when the run or authority changes", async () => {
    access.rank = AUTHORITY_RANK.AdminAuthority;
    access.lookup.mockResolvedValueOnce({ engineeringImpactsPath: impactsPath });
    access.lookup.mockResolvedValueOnce(null);
    const { rerender } = render(<CoverageChecklistPanel items={[contradiction]} runId="run-a" />);
    const link = { name: "Open engineering case impacts" };
    expect(await screen.findByRole("link", link)).toHaveAttribute(
      "href",
      "/governance/infrastructure/engineering-coverage-impacts?caseId=11111111-1111-4111-8111-111111111111&runId=run-a&findingId=scoped-finding",
    );
    expect(access.lookup).toHaveBeenNthCalledWith(1, "run-a", contradiction.findingId);
    expect(screen.getByRole("list", { name: "Competing observations" })).toHaveTextContent("receipt-a");

    rerender(<CoverageChecklistPanel items={[contradiction]} runId="run-b" />);
    expect(screen.queryByRole("link", link)).not.toBeInTheDocument();
    await waitFor(() => expect(access.lookup).toHaveBeenNthCalledWith(2, "run-b", contradiction.findingId));

    access.rank = AUTHORITY_RANK.ExecuteAuthority;
    rerender(<CoverageChecklistPanel items={[contradiction]} runId="run-c" />);
    expect(screen.queryByRole("link", link)).not.toBeInTheDocument();
    expect(access.lookup).toHaveBeenCalledTimes(2);
    expect(screen.getByRole("button", { name: "Download unresolved evidence report" })).toBeInTheDocument();
  });

  it("does not request a case link for unbound evidence even for an admin", () => {
    access.rank = AUTHORITY_RANK.AdminAuthority;
    render(<CoverageChecklistPanel items={[contradiction]} />);
    expect(screen.queryByRole("link", { name: "Open engineering case impacts" })).not.toBeInTheDocument();
    expect(access.lookup).not.toHaveBeenCalled();
  });
});
