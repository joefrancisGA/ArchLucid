import { render, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { InfraDiagramsSnapshotPickerOptions } from "./InfraDiagramsSnapshotPickerOptions";

describe("InfraDiagramsSnapshotPickerOptions", () => {
  it("shows loading placeholder while snapshots are loading", () => {
    const { container } = render(
      <InfraDiagramsSnapshotPickerOptions
        loadingSnapshots={true}
        diagramsSubscriptionChosen={false}
        snapshotsEmpty={false}
        visibleSnapshots={[]}
        selectedSnapshotId=""
        selectedSnapshotVisibleInSubscriptionFilter={false}
        formatSnapshotPickerLabel={vi.fn()}
      />,
    );

    expect(within(container).getByText("Loading snapshots…")).toBeInTheDocument();
  });

  it("prompts for subscription before listing snapshots", () => {
    const { container } = render(
      <InfraDiagramsSnapshotPickerOptions
        loadingSnapshots={false}
        diagramsSubscriptionChosen={false}
        snapshotsEmpty={false}
        visibleSnapshots={[]}
        selectedSnapshotId=""
        selectedSnapshotVisibleInSubscriptionFilter={false}
        formatSnapshotPickerLabel={vi.fn()}
      />,
    );

    expect(within(container).getByText("Select a subscription first")).toBeInTheDocument();
  });

  it("distinguishes global empty snapshots from subscription-filtered empty", () => {
    const { container: emptyGlobally } = render(
      <InfraDiagramsSnapshotPickerOptions
        loadingSnapshots={false}
        diagramsSubscriptionChosen={true}
        snapshotsEmpty={true}
        visibleSnapshots={[]}
        selectedSnapshotId=""
        selectedSnapshotVisibleInSubscriptionFilter={false}
        formatSnapshotPickerLabel={vi.fn()}
      />,
    );

    expect(within(emptyGlobally).getByText("No snapshots available")).toBeInTheDocument();

    const { container: filteredEmpty } = render(
      <InfraDiagramsSnapshotPickerOptions
        loadingSnapshots={false}
        diagramsSubscriptionChosen={true}
        snapshotsEmpty={false}
        visibleSnapshots={[]}
        selectedSnapshotId=""
        selectedSnapshotVisibleInSubscriptionFilter={false}
        formatSnapshotPickerLabel={vi.fn()}
      />,
    );

    expect(within(filteredEmpty).getByText("No snapshots for this subscription")).toBeInTheDocument();
  });

  it("renders placeholder when selected snapshot is hidden from subscription filter", () => {
    const formatLabel = vi.fn((snapshot: { snapshotId: string }) => `label:${snapshot.snapshotId}`);

    const { container } = render(
      <InfraDiagramsSnapshotPickerOptions
        loadingSnapshots={false}
        diagramsSubscriptionChosen={true}
        snapshotsEmpty={false}
        visibleSnapshots={[
          {
            snapshotId: "11111111-1111-1111-1111-111111111111",
            subscriptionId: "sub-1",
            subscriptionName: "Prod",
            capturedUtc: "2026-01-01T00:00:00Z",
            captureStatus: 1,
            resourceCount: 1,
            relationshipCount: 0,
          },
        ]}
        selectedSnapshotId="snap-hidden"
        selectedSnapshotVisibleInSubscriptionFilter={false}
        formatSnapshotPickerLabel={formatLabel}
      />,
    );

    expect(within(container).getByText("Select a snapshot")).toBeInTheDocument();
    expect(formatLabel).toHaveBeenCalledWith(
      expect.objectContaining({ snapshotId: "11111111-1111-1111-1111-111111111111" }),
    );
  });
});
