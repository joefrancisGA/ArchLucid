import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ArchitectureDiagramInferredPanel } from "@/components/architecture/ArchitectureDiagramInferredPanel";
import { ARCHITECTURE_DIAGRAM_INFERRED_REVIEW_HELPER } from "@/lib/architecture/architecture-diagram-copy";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

const model: ArchitectureDiagramModel = {
  nodes: [
    {
      id: "system_billing",
      label: "Billing adapter",
      kind: "system",
      provenance: "inferred",
      removed: false,
      accepted: false,
      entityFingerprint: "billing",
    },
    {
      id: "system_removed",
      label: "Removed cache",
      kind: "system",
      provenance: "inferred",
      removed: true,
      accepted: false,
      entityFingerprint: "removed",
    },
  ],
  edges: [],
  trustBoundaryLabels: [],
  skippedUnlabeledEntityCount: 0,
  unmatchedDataFlows: [],
  entitySectionHonestyLines: [],
};

describe("ArchitectureDiagramInferredPanel", () => {
  it("supports accept, remove, and restore without opening the editor modal", () => {
    const onNodeOverride = vi.fn();

    render(<ArchitectureDiagramInferredPanel model={model} canEdit onNodeOverride={onNodeOverride} />);

    expect(screen.getByTestId("architecture-diagram-inferred-list")).toBeInTheDocument();
    expect(screen.getByText(ARCHITECTURE_DIAGRAM_INFERRED_REVIEW_HELPER)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Accept inference" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Remove inference" })).toBeInTheDocument();
    expect(screen.getByTestId("architecture-diagram-inferred-note-system_billing")).toHaveTextContent(
      "No source span was stored for this inferred component.",
    );
    fireEvent.click(screen.getByTestId("architecture-diagram-accept-system_billing"));
    expect(onNodeOverride).toHaveBeenCalled();

    expect(screen.getByRole("button", { name: "Restore inference" })).toBeInTheDocument();
    fireEvent.click(screen.getByTestId("architecture-diagram-restore-system_removed"));
    expect(onNodeOverride).toHaveBeenCalledTimes(2);
  });

  it("shows inferenceNote when the generate path stored a section reason", () => {
    const modelWithNote: ArchitectureDiagramModel = {
      ...model,
      nodes: [
        {
          id: "system_keyvault",
          label: "Key Vault",
          kind: "system",
          provenance: "inferred",
          removed: false,
          accepted: false,
          entityFingerprint: "keyvault",
          inferenceNote: "Inferred from brief section: security-controls",
        },
      ],
    };

    render(
      <ArchitectureDiagramInferredPanel model={modelWithNote} canEdit onNodeOverride={vi.fn()} />,
    );

    expect(screen.getByTestId("architecture-diagram-inferred-note-system_keyvault")).toHaveTextContent(
      "Inferred from brief section: security-controls",
    );
  });
});
