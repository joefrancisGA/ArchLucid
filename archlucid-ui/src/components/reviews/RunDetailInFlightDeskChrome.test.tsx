import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import type { TrackedInFlightOperation } from "@/lib/operations/in-flight-operations-store";

const inFlightOperationsMock = vi.hoisted((): TrackedInFlightOperation[] => []);

vi.mock("@/hooks/use-shell-in-flight-operations", () => ({
  useShellInFlightOperations: () => inFlightOperationsMock,
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: true }),
}));

vi.mock("next/link", () => ({
  default: ({ href, children, ...rest }: { href: string; children: React.ReactNode }) => (
    <a href={href} {...rest}>{children}</a>
  ),
}));

import { RunDetailInFlightDeskChrome } from "@/components/reviews/RunDetailInFlightDeskChrome";
import { architectureIdentityPath } from "@/lib/architecture/architecture-routes";

describe("RunDetailInFlightDeskChrome (IS-09 / WS-17)", () => {
  beforeEach(() => {
    inFlightOperationsMock.length = 0;
  });

  it("keeps the active review out of its sibling queue", () => {
    for (const runId of ["run-a", "run-b"]) {
      inFlightOperationsMock.push({
        operationId: `op-${runId}`,
        title: `Review ${runId}`,
        href: `/architecture/reviews/${runId}`,
        startedAtMs: 1_700_000_000_000,
        stepLabel: "Building graph",
        state: "Running",
        heartbeatUtc: null,
        runId,
        architectureId: null,
        retainUntilConsumed: false,
        terminalToastShown: false,
      });
    }

    render(<RunDetailInFlightDeskChrome runId="run-a" pipelineBanner={<div>Running</div>} />);

    expect(screen.getByTestId("review-detail-sibling-in-flight-open-op-run-b")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-b?reviewTab=activity",
    );
    expect(screen.queryByTestId("review-detail-sibling-in-flight-open-op-run-a")).toBeNull();
  });

  it("shows pipeline banner, escape copy, and sibling queue without blocking the workspace", () => {
    render(
      <RunDetailInFlightDeskChrome
        runId="run-a"
        pipelineBanner={<div data-testid="pipeline-banner">Running</div>}
      />,
    );

    expect(screen.getByTestId("run-detail-in-flight-desk-chrome")).toBeInTheDocument();
    expect(screen.getByTestId("pipeline-banner")).toBeInTheDocument();
    expect(screen.getByTestId("run-detail-in-flight-desk-escape-copy")).toHaveTextContent(/architecture desk/i);
    expect(screen.getByTestId("run-detail-in-flight-desk-escape-copy")).not.toHaveTextContent(/stay on this page/i);
    expect(screen.getByTestId("review-detail-sibling-in-flight-empty")).toBeInTheDocument();
    expect(document.body.textContent ?? "").not.toMatch(/%/);
  });

  it("links back to the architecture desk when architectureId is known", () => {
    render(
      <RunDetailInFlightDeskChrome
        runId="run-a"
        architectureId="arch-42"
        pipelineBanner={<div data-testid="pipeline-banner">Running</div>}
      />,
    );

    expect(screen.getByTestId("run-detail-in-flight-desk-continue-link")).toHaveAttribute(
      "href",
      architectureIdentityPath("arch-42"),
    );
  });
});
