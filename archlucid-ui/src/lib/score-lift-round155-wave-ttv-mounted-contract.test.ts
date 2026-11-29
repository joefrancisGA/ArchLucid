import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round155 wave TTV mounted contract", () => {
  it("mounts time-to-value strips on buyer paths called out in the TTV batch", () => {
    const findings = readUiSource("app/(operator)/governance/findings/_sections/GovernanceFindingsQueueOutcomeSection.tsx");
    expect(findings).toContain("governance-findings-empty-time-to-value-next-step");
    expect(findings).toContain("governance-assigned-to-me-empty-time-to-value-next-step");

    const accelerator = readUiSource("app/(operator)/administration/securenow-accelerator-index/SecureNowAcceleratorIndexPageView.tsx");
    expect(accelerator).toContain("securenow-accelerator-index-time-to-value-next-step");

    const extract = readUiSource("app/(operator)/administration/extract-upload/_sections/ExtractUploadAcceptedPackagePanel.tsx");
    expect(extract).toContain("extract-upload-accepted-time-to-value-next-step");

    const blocked = readUiSource("components/product-line/ProductLineRouteBlockedView.tsx");
    expect(blocked).toContain("product-line-route-gate-blocked-time-to-value");

    const compare = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareInsufficientFinalizedEmptyState.tsx");
    expect(compare).toContain("compare-insufficient-finalized-sealed-review-buyer-path");

    const intake = readUiSource("app/(operator)/architecture/reviews/new/ArchitectureReviewNewSealedPackageCallout.tsx");
    expect(intake).toContain("architecture-review-new-tenant-vs-sample-line");
  });
});
