import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { ArchitectureCreatedHomeViewport } from "@/components/architecture/ArchitectureCreatedHomeViewport";
import { ARCHITECTURE_CREATED_CONFIRMATION_FROM_BRIEF } from "@/lib/architecture/architecture-created-home-copy";
import { buildArchitectureCreatedHomeModel } from "@/lib/architecture/architecture-created-home-model";

describe("ArchitectureCreatedHomeViewport", () => {
  it("renders architecture identity, summary, and a single primary action", () => {
    const model = buildArchitectureCreatedHomeModel({
      runId: "run-1",
      architectureName: "Retail API platform",
      architectureOverview:
        "A customer-facing retail API on Azure with private networking, Entra ID sign-in, and EU data residency requirements for payment isolation.",
      businessOutcome: "Launch a resilient retail API with clear compliance boundaries.",
      peopleAndSystems: [{ label: "Store associate", kind: "Human" }],
      ownerLabel: "alex@example.com",
      lastUpdatedLabel: "Jul 11, 2026",
      workspaceStatus: { label: "Draft", kind: "draft", statusTagKind: "neutral" },
      assessmentInProgress: false,
      hasArtifacts: false,
      correctionHref: "/architecture/reviews/new?path=guided-intake&rerun=run-1",
      gapAssertion: { businessOutcome: true, peopleAndSystems: true },
      gapSourceCapturedAtUtc: null,
      submittedBriefStored: true,
    });

    render(<ArchitectureCreatedHomeViewport model={model} />);

    expect(screen.getByText(ARCHITECTURE_CREATED_CONFIRMATION_FROM_BRIEF)).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 1, name: "Retail API platform" })).toBeInTheDocument();
    expect(screen.getByText("Business purpose")).toBeInTheDocument();
    const primary = screen.getByRole("link", { name: "Run initial assessment" });
    expect(primary).toBe(screen.getByTestId("architecture-created-primary-action"));
    expect(primary).toHaveAttribute(
      "href",
      "/architecture/reviews/run-1?reviewTab=activity&fromGeneration=1&intent=create-architecture",
    );
    expect(screen.queryByText("Review")).not.toBeInTheDocument();
  });

  it("labels missing owner and uses completed timestamp prefix when provided", () => {
    const model = buildArchitectureCreatedHomeModel({
      runId: "run-2",
      architectureName: "Retail API platform",
      architectureOverview:
        "A customer-facing retail API on Azure with private networking, Entra ID sign-in, and EU data residency requirements for payment isolation.",
      businessOutcome: "Launch a resilient retail API with clear compliance boundaries.",
      peopleAndSystems: [{ label: "Store associate", kind: "Human" }],
      ownerLabel: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
      lastUpdatedLabel: "Jul 11, 2026",
      homeTimestampPrefix: "Completed",
      workspaceStatus: { label: "Draft", kind: "draft", statusTagKind: "neutral" },
      assessmentInProgress: false,
      hasArtifacts: false,
      correctionHref: "/architecture/reviews/new?path=guided-intake&rerun=run-2",
      gapAssertion: { businessOutcome: true, peopleAndSystems: true },
      gapSourceCapturedAtUtc: null,
      submittedBriefStored: true,
    });

    render(<ArchitectureCreatedHomeViewport model={model} />);

    expect(screen.getByText("Owner name was not stored.")).toBeInTheDocument();
    expect(screen.getByText(/Completed Jul 11, 2026/)).toBeInTheDocument();
  });
});
