import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { ReviewPackageEvidenceDensityStrip } from "@/components/usability/ReviewPackageEvidenceDensityStrip";

describe("ReviewPackageEvidenceDensityStrip (P-13)", () => {
  it("labels a missing finding count as not stored", () => {
    render(
      <ReviewPackageEvidenceDensityStrip
        findingCount={null}
        evidenceArtifactCount={2}
        policiesCheckedLabel={null}
        governanceApprovalLabel={null}
        auditTrailHref={null}
      />,
    );

    expect(screen.getByText("Finding count was not stored.")).toBeInTheDocument();
  });

  it("shows stored findings and evidence links under their own labels", () => {
    render(
      <ReviewPackageEvidenceDensityStrip
        findingCount={3}
        evidenceArtifactCount={7}
        policiesCheckedLabel={null}
        governanceApprovalLabel={null}
        auditTrailHref={null}
      />,
    );

    expect(screen.getByText("Findings", { selector: "dt" }).nextElementSibling).toHaveTextContent(/^3$/);
    expect(screen.getByText("Evidence links", { selector: "dt" }).nextElementSibling).toHaveTextContent(/^7$/);
    expect(screen.queryByText("Finding count was not stored.")).not.toBeInTheDocument();
  });
});
