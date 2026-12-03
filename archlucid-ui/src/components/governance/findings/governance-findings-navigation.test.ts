import { afterEach, beforeEach, describe, expect, it } from "vitest";

import { writeCachedLastOpenArchitectureId } from "@/lib/desk-continuity-preference";

import {
  governanceFindingDetailKeyboardActivate,
  governanceFindingManifestRecordHref,
  governanceFindingQueueFindingsWorkspaceHref,
  governanceFindingQueuePrimaryInspectHref,
  governanceFindingQueueRowNeedsDispositionRecording,
  governanceFindingQueueRowReviewHrefForRow,
  governanceFindingQueueRowTitleInspectHref,
  navigateGovernanceFindingDetail,
} from "@/components/governance/findings/governance-findings-navigation";
import { resolveFirstReviewSpineOpenGateSectionId } from "@/lib/reviews/first-review-spine-band";
import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";

beforeEach(() => writeCachedLastOpenArchitectureId(null));
afterEach(() => writeCachedLastOpenArchitectureId(null));

function queueRow(overrides: Partial<GovernanceFindingQueueRow>): GovernanceFindingQueueRow {
  return {
    runId: "run-1",
    runLabel: "Run 1",
    manifestId: "",
    findingId: "finding-1",
    title: "Exposure path",
    severity: "High",
    category: "Storage",
    status: "Open",
    recommended: "Fix",
    recordKind: "finding",
    ...overrides,
  };
}

describe("governanceFindingQueuePrimaryInspectHref", () => {
  it("routes open decision-grade rows to the findings workspace deep link", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: null,
    });

    expect(governanceFindingQueueRowNeedsDispositionRecording(row)).toBe(true);
    expect(governanceFindingQueuePrimaryInspectHref(row)).toBe(
      "/architecture/reviews/run-1?reviewTab=findings&findingId=finding-1#run-detail-first-review-spine-findings",
    );
  });

  it("does not create an inspect link without a stored run id", () => {
    expect(governanceFindingQueuePrimaryInspectHref(queueRow({ runId: "" }))).toBeNull();
    expect(governanceFindingQueueRowTitleInspectHref(queueRow({ runId: "" }))).toBeNull();
  });

  it("keeps evidence-trace inspect when disposition is already recorded", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: "Accepted",
    });

    expect(governanceFindingQueueRowNeedsDispositionRecording(row)).toBe(false);
    expect(governanceFindingQueuePrimaryInspectHref(row)).toBe(
      "/architecture/reviews/run-1/findings/finding-1/evidence-trace",
    );
  });

  it("routes the review column to findings workspace when disposition is open", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: null,
    });

    expect(governanceFindingQueueRowReviewHrefForRow(row)).toBe(
      "/architecture/reviews/run-1?reviewTab=findings&findingId=finding-1#run-detail-first-review-spine-findings",
    );
  });

  it("routes title links through primary inspect for open decision-grade rows", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: null,
    });

    expect(governanceFindingQueueRowTitleInspectHref(row)).toBe(
      governanceFindingQueuePrimaryInspectHref(row),
    );
  });
});

describe("navigateGovernanceFindingDetail row overload", () => {
  it("uses primary inspect href for open decision-grade rows", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: null,
    });
    const pushed: string[] = [];
    const router = { push: (href: string) => pushed.push(href) };

    navigateGovernanceFindingDetail(router as never, row);

    expect(pushed).toEqual([governanceFindingQueuePrimaryInspectHref(row)]);
  });

  it("keyboard activate on row pushes primary inspect href", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: null,
    });
    const pushed: string[] = [];
    const router = { push: (href: string) => pushed.push(href) };

    const activated = governanceFindingDetailKeyboardActivate(
      { key: "Enter", preventDefault: () => undefined } as never,
      router as never,
      row,
    );

    expect(activated).toBe(true);
    expect(pushed).toEqual([governanceFindingQueuePrimaryInspectHref(row)]);
  });

  it("ignores non-activation keys on a row", () => {
    const row = queueRow();
    const pushed: string[] = [];
    const router = { push: (href: string) => pushed.push(href) };
    let prevented = false;

    const activated = governanceFindingDetailKeyboardActivate(
      {
        key: "ArrowDown",
        preventDefault: () => {
          prevented = true;
        },
      } as never,
      router as never,
      row,
    );

    expect(activated).toBe(false);
    expect(prevented).toBe(false);
    expect(pushed).toEqual([]);
  });
});

describe("governance queue review landing URL", () => {
  it("preserves findings tab, findingId, and spine hash for queue disposition handoff", () => {
    const href = governanceFindingQueueFindingsWorkspaceHref("run-1", "finding-9");
    const url = new URL(href, "https://example.test");

    expect(url.pathname).toBe("/architecture/reviews/run-1");
    expect(url.searchParams.get("reviewTab")).toBe("findings");
    expect(url.searchParams.get("findingId")).toBe("finding-9");
    expect(url.hash).toBe(`#${resolveFirstReviewSpineOpenGateSectionId("findings")}`);
  });

  it("does not substitute cached architecture when review scope is unknown", () => {
    writeCachedLastOpenArchitectureId("architecture-queue-disposition");

    const href = governanceFindingQueueFindingsWorkspaceHref("run-1", "finding-9");
    const url = new URL(href, "https://example.test");

    expect(url.pathname).toBe("/architecture/reviews/run-1");
    expect(url.searchParams.get("reviewTab")).toBe("findings");
    expect(url.searchParams.get("findingId")).toBe("finding-9");
  });

  it("matches primary inspect href for open decision-grade queue rows", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: null,
      findingId: "finding-9",
    });

    expect(governanceFindingQueuePrimaryInspectHref(row)).toBe(
      governanceFindingQueueFindingsWorkspaceHref(row.runId, row.findingId),
    );
  });

  it("uses nested desk when queue inspect options include architecture id", () => {
    const row = queueRow({
      classification: "DecisionGradeFinding",
      latestDisposition: null,
      findingId: "finding-9",
    });

    expect(
      governanceFindingQueuePrimaryInspectHref(row, { architectureId: "arch-desk" }),
    ).toBe(
      "/architecture/architectures/arch-desk/reviews/run-1?reviewTab=findings&findingId=finding-9#run-detail-first-review-spine-findings",
    );
    expect(
      governanceFindingQueueFindingsWorkspaceHref("run-1", "finding-9", {
        architectureId: "arch-desk",
      }),
    ).toBe(
      "/architecture/architectures/arch-desk/reviews/run-1?reviewTab=findings&findingId=finding-9#run-detail-first-review-spine-findings",
    );
  });
});

describe("governanceFindingManifestRecordHref", () => {
  it("opens signed record when manifest id is stored", () => {
    expect(governanceFindingManifestRecordHref("run-1", "manifest-uuid-1")).toBe(
      "/governance/sealed-records/manifest-uuid-1",
    );
  });

  it("uses scoped review open when manifest is absent", () => {
    writeCachedLastOpenArchitectureId("architecture-manifest-fallback");

    expect(governanceFindingManifestRecordHref("run-9", "")).toBe(
      "/architecture/architectures/architecture-manifest-fallback/reviews/run-9",
    );
  });
});
