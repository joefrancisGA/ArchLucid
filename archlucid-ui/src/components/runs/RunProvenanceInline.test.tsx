import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { RunProvenanceInline } from "@/components/runs/RunProvenanceInline";

import type { RunSummary } from "@/types/authority";

const minimalRun = (overrides: Partial<RunSummary> = {}): RunSummary => ({
  runId: "00000000-0000-0000-0000-000000000001",
  projectId: "p",
  createdUtc: "2026-01-01T00:00:00.000Z",
  ...overrides,
});

describe("RunProvenanceInline", () => {
  it("renders four stage markers", () => {
    render(<RunProvenanceInline run={minimalRun({ hasContextSnapshot: true })} />);
    const list = screen.getByRole("list", { name: /review trail status/i });

    expect(list.querySelectorAll("li")).toHaveLength(4);
  });

  it("shows Review complete when buyer polished and all stages present", () => {
    render(
      <RunProvenanceInline
        buyerPolished
        run={minimalRun({
          hasContextSnapshot: true,
          hasGraphSnapshot: true,
          hasFindingsSnapshot: true,
          hasGoldenManifest: true,
        })}
      />,
    );

    expect(screen.getByTestId("run-provenance-inline-summary")).toHaveTextContent("Review complete");
  });

  it("uses Risks reviewed chip label when buyer polished and findings snapshot present", () => {
    render(
      <RunProvenanceInline
        buyerPolished
        run={minimalRun({
          hasContextSnapshot: true,
          hasFindingsSnapshot: true,
        })}
      />,
    );

    expect(screen.getByText("Risks reviewed")).toBeInTheDocument();
  });

  it("labels undefined snapshot flags as not stored (P-13)", () => {
    render(<RunProvenanceInline run={minimalRun()} />);

    expect(screen.getByText("Context snapshot status was not stored.")).toBeInTheDocument();
  });

  it("labels false snapshot flags as not captured (P-13)", () => {
    render(<RunProvenanceInline run={minimalRun({ hasContextSnapshot: false })} />);

    expect(screen.getByText("Context was not captured.")).toBeInTheDocument();
    expect(screen.queryByText(/· …/)).not.toBeInTheDocument();
  });

  it("does not show Review complete when buyer polished but manifest is missing", () => {
    render(
      <RunProvenanceInline
        buyerPolished
        run={minimalRun({
          hasContextSnapshot: true,
          hasGraphSnapshot: true,
          hasFindingsSnapshot: true,
          hasGoldenManifest: false,
        })}
      />,
    );

    expect(screen.getByTestId("run-provenance-inline-summary")).not.toHaveTextContent("Review complete");
  });
});
