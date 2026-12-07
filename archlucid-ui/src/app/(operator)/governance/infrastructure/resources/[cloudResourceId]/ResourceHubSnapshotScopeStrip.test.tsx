import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { ResourceHubSnapshotScopeStrip } from "./ResourceHubSnapshotScopeStrip";

describe("ResourceHubSnapshotScopeStrip", () => {
  it("links the run id to the architecture review workspace when runId is present", () => {
    render(
      <ResourceHubSnapshotScopeStrip
        snapshotId=""
        snapshotPinned={false}
        runId="run-1"
      />,
    );

    const runLink = screen.getByRole("link", { name: "run-1" });

    expect(runLink).toHaveAttribute("href", "/architecture/reviews/run-1");
    expect(screen.getByRole("button", { name: "Copy architecture review run id" })).toBeInTheDocument();
  });
});