import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const searchParamsState = { value: "" };

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal, {
    useSearchParams: () => new URLSearchParams(searchParamsState.value),
  });
});

import { EngineeringCoverageGapImpactsShellClient } from "./EngineeringCoverageGapImpactsShellClient";

describe("EngineeringCoverageGapImpactsShellClient", () => {
  it("omits return link when snapshotId pin is missing", () => {
    searchParamsState.value = "caseId=11111111-1111-4111-8111-111111111111&runId=run-1";
    render(<EngineeringCoverageGapImpactsShellClient />);

    expect(screen.getByTestId("engineering-coverage-impacts-shell")).toBeInTheDocument();
    expect(screen.queryByTestId("engineering-impacts-return-diagram-reconcile")).not.toBeInTheDocument();
  });

  it("builds return href when run and snapshot pins are present", () => {
    searchParamsState.value =
      "caseId=11111111-1111-4111-8111-111111111111&runId=f0011500-0000-4000-8000-000000000001&snapshotId=snap-1&findingId=finding-a";
    render(<EngineeringCoverageGapImpactsShellClient />);

    const link = screen.getByTestId("engineering-impacts-return-diagram-reconcile");
    expect(link).toHaveAttribute("href", expect.stringContaining("diagram-reconcile"));
    expect(link.getAttribute("href")).toContain("snapshotId=snap-1");
  });
});