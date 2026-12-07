import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { GOVERNANCE_STANDARDS_AND_RULES_PATH } from "@/lib/governance/governance-route-paths";
import {
  standardsRulesEvidenceCoverageHrefFromSearch,
  standardsRulesLinkedFindingsHrefFromSearch,
  standardsRulesResetFiltersHrefFromSearch,
} from "@/lib/governance/standards-rules-filters-url";

import { StandardsRulesSummaryStrip } from "./StandardsRulesSummaryStrip";

const replace = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace }),
  usePathname: () => GOVERNANCE_STANDARDS_AND_RULES_PATH,
  useSearchParams: () => new URLSearchParams("runId=r1&q=encryption"),
}));

const summary = {
  standardsInScope: 3,
  rulesEnforced: 6,
  rulesWithLinkedFindings: 2,
  evidencedRules: 4,
  evidenceCoverageLabel: "67%",
  contributingPolicyPacks: [],
};

describe("StandardsRulesSummaryStrip", () => {
  it("updates the URL via router.replace when KPI cards are clicked", () => {
    replace.mockClear();

    render(<StandardsRulesSummaryStrip summary={summary} />);

    const currentSearch = "runId=r1&q=encryption";
    const pathname = GOVERNANCE_STANDARDS_AND_RULES_PATH;

    fireEvent.click(screen.getByTestId("standards-rules-summary-standards").querySelector("button")!);
    expect(replace).toHaveBeenLastCalledWith(
      standardsRulesResetFiltersHrefFromSearch(currentSearch, pathname),
      { scroll: false },
    );

    fireEvent.click(screen.getByTestId("standards-rules-summary-findings").querySelector("button")!);
    expect(replace).toHaveBeenLastCalledWith(
      standardsRulesLinkedFindingsHrefFromSearch(currentSearch, "linked", pathname),
      { scroll: false },
    );

    fireEvent.click(screen.getByTestId("standards-rules-summary-evidence").querySelector("button")!);
    expect(replace).toHaveBeenLastCalledWith(
      standardsRulesEvidenceCoverageHrefFromSearch(currentSearch, "unevidenced", pathname),
      { scroll: false },
    );
  });
});