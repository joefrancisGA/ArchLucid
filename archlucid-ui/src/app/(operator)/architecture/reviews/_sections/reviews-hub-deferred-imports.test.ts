import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

import { describe, expect, it } from "vitest";

import { readDeferredChunkImportLoaderSource } from "@/lib/operator/deferred-chunk-import-loader-source.test-helper";

const sectionsDir = dirname(fileURLToPath(import.meta.url));

const pageViewSource = readFileSync(join(sectionsDir, "RunsPageView.tsx"), "utf8");
const pageHeaderSource = readFileSync(join(sectionsDir, "ReviewsHubPageHeader.tsx"), "utf8");
const deferredSource = readFileSync(join(sectionsDir, "reviews-hub-deferred-chunks.tsx"), "utf8");
const manifestLoaderSource = readDeferredChunkImportLoaderSource();

const bannedStaticImports = [
  '@/components/operator/OperatorWelcomeOnboarding"',
  './ReviewsHubExploreSamples"',
  './ReviewsHubPackageIncludes"',
  '@/components/BeforeAfterDeltaPanel"',
  '@/components/runs/RunsIndexBeforeAfterPanel"',
  '@/components/runs/RunsListAggregateErrorBoundary"',
  '@/app/(operator)/architecture/reviews/_sections/ReviewsHubReviewInventory"',
  './ReviewsHubDisclosuresClient"',
  '@/app/(operator)/architecture/reviews/_sections/ReviewsHubDisclosuresClient"',
  './ReviewsHubResumeDrafts"',
  '@/app/(operator)/architecture/reviews/_sections/ReviewsHubResumeDrafts"',
  '@/components/product-line/ArchLucidSealedReviewBuyerPathAuto"',
  './ReviewsHubContinueReviewStrip"',
  '@/components/operator-home/OperatorHomeWorkingOpenGateStrip"',
  '@/components/runs/RunsListProofHeadline"',
] as const;

describe("reviews hub deferred imports (TB-934)", () => {
  it("keeps below-fold panels off the page view static import graph", () => {
    for (const bannedImport of bannedStaticImports) {
      expect(pageViewSource).not.toContain(bannedImport);
    }

    expect(pageViewSource).toContain("reviews-hub-deferred-chunks");
    expect(pageViewSource).toContain("OperatorWelcomeOnboardingDeferred");
    expect(pageViewSource).toContain("ReviewsHubReviewInventoryDeferred");
    expect(pageViewSource).toContain("RunsListAggregateErrorBoundaryDeferred");
    expect(pageViewSource).toContain("ReviewsHubDisclosuresClientDeferred");
    expect(pageViewSource).toContain("ReviewsHubResumeDraftsDeferred");
    expect(pageViewSource).toContain("ArchLucidSealedReviewBuyerPathAutoDeferred");
    expect(pageViewSource).toContain("ReviewsHubContinueReviewStripDeferred");
    expect(pageViewSource).toContain("OperatorHomeWorkingOpenGateStripDeferred");
    expect(pageHeaderSource).toContain("RunsListProofHeadlineDeferred");
    expect(pageHeaderSource).not.toContain('@/components/runs/RunsListProofHeadline"');
  });

  it("dynamic-imports deferred reviews hub panels via manifest loaders", () => {
    expect(deferredSource).toContain("createDeferredComponentFromManifest");
    expect(deferredSource).not.toContain("next/dynamic");
    expect(manifestLoaderSource).toContain('import("@/components/operator/OperatorWelcomeOnboarding")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/_sections/ReviewsHubExploreSamples")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/_sections/ReviewsHubPackageIncludes")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/BeforeAfterDeltaPanel")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunsIndexBeforeAfterPanel")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunsListAggregateErrorBoundary")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/_sections/ReviewsHubReviewInventory")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/_sections/ReviewsHubDisclosuresClient")',
    );
    expect(deferredSource).toContain("reviews-hub-inventory");
    expect(deferredSource).toContain("reviews-hub-before-after-delta");
    expect(deferredSource).toContain("reviews-hub-disclosures");
    expect(deferredSource).toContain("reviews-hub-resume-drafts");
    expect(deferredSource).toContain("reviews-hub-sealed-review-buyer-path");
    expect(deferredSource).toContain("reviews-hub-proof-headline");
    expect(deferredSource).toContain("reviews-hub-continue-review-strip");
    expect(deferredSource).toContain("reviews-hub-working-open-gate-strip");
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/_sections/ReviewsHubResumeDrafts")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/components/product-line/ArchLucidSealedReviewBuyerPathAuto")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunsListProofHeadline")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/_sections/ReviewsHubContinueReviewStrip")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/components/operator-home/OperatorHomeWorkingOpenGateStrip")',
    );
  });
});
