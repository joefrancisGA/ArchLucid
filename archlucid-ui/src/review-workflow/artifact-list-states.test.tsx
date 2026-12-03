import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { ManifestDetailDeliverablesCard } from "@/app/(operator)/governance/sealed-records/[manifestId]/_sections/ManifestDetailDeliverablesCard";

const emptyDeliverables = {
  manifestId: "manifest-1",
  runId: "run-1",
  buyerPolishedLayout: false,
  artifacts: [],
  artifactsMalformed: null,
};

describe("Sealed review artifact list states", () => {
  it("shows a load warning rather than the empty state on a failed response", () => {
    render(
      <ManifestDetailDeliverablesCard
        {...emptyDeliverables}
        artifactsFailure={{
          message: "Connection refused",
          problem: null,
          correlationId: "artifact-load-1",
          httpStatus: 503,
          retryAfterSeconds: null,
        }}
      />,
    );

    expect(screen.getByText("Artifact list could not be loaded.")).toBeInTheDocument();
    expect(screen.getByText("Connection refused")).toBeInTheDocument();
    expect(screen.queryByTestId("manifest-deliverables-empty-state")).not.toBeInTheDocument();
    expect(screen.queryByRole("columnheader", { name: "Artifact" })).not.toBeInTheDocument();
  });

  it("shows a valid empty state without a load failure warning or table", () => {
    render(<ManifestDetailDeliverablesCard {...emptyDeliverables} artifactsFailure={null} />);

    expect(screen.getByTestId("manifest-deliverables-empty-state")).toBeInTheDocument();
    expect(screen.getByText("valid empty result")).toBeInTheDocument();
    expect(screen.queryByText("Artifact list could not be loaded.")).not.toBeInTheDocument();
    expect(screen.queryByRole("columnheader", { name: "Artifact" })).not.toBeInTheDocument();
  });
});
