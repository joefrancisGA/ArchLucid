import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ArchitectureDiagramRegenerateMergeDialog } from "@/components/architecture/ArchitectureDiagramRegenerateMergeDialog";
import { ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_APPLY } from "@/lib/architecture/architecture-diagram-copy";
import type { MergeArchitectureDiagramVersionsResult } from "@/lib/architecture/merge-architecture-diagram-versions";

const mergePreview: MergeArchitectureDiagramVersionsResult = {
  merged: {
    nodes: [],
    edges: [],
    trustBoundaryLabels: [],
    skippedUnlabeledEntityCount: 0,
    unmatchedDataFlows: [],
    entitySectionHonestyLines: [],
  },
  userOnlyNodeIds: [],
  incomingOnlyNodeIds: [],
  conflicts: [
    {
      id: "shared",
      userLabel: "User label",
      incomingLabel: "Incoming label",
    },
  ],
};

describe("ArchitectureDiagramRegenerateMergeDialog", () => {
  it("disables apply until confirmed and passes explicit take-incoming choices", () => {
    const onApplyMerge = vi.fn();

    render(
      <ArchitectureDiagramRegenerateMergeDialog
        open
        mergePreview={mergePreview}
        onOpenChange={vi.fn()}
        onApplyMerge={onApplyMerge}
        onDiscardEdits={vi.fn()}
      />,
    );

    const applyButton = screen.getByRole("button", { name: ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_APPLY });

    expect(applyButton).toBeDisabled();

    fireEvent.click(screen.getByTestId("architecture-diagram-regenerate-merge-confirm"));
    expect(applyButton).not.toBeDisabled();

    fireEvent.click(screen.getByTestId("architecture-diagram-regenerate-merge-take-incoming-shared"));
    fireEvent.click(applyButton);

    expect(onApplyMerge).toHaveBeenCalledWith(["shared"]);
  });
});