import { afterEach, describe, expect, it, vi } from "vitest";

import {
  REVIEW_DETAIL_DEFAULT_TAB,
  buildReviewDetailTabHref,
  readReviewDetailFindingIdFromWindowLocation,
  readReviewDetailTabFromHref,
  readReviewDetailTabFromWindowLocation,
  resolveReviewDetailTab,
  resolveReviewDetailTabFromHash,
  resolveReviewDetailTabFromLocation,
  writeReviewDetailFindingIdToUrl,
  writeReviewDetailTabToUrl,
} from "@/lib/review-detail-workspace-tabs";

describe("review-detail-workspace-tabs", () => {
  it("resolves unknown tab params to overview", () => {
    expect(resolveReviewDetailTab(null)).toBe(REVIEW_DETAIL_DEFAULT_TAB);
    expect(resolveReviewDetailTab("not-a-tab")).toBe(REVIEW_DETAIL_DEFAULT_TAB);
    expect(resolveReviewDetailTab("findings")).toBe("findings");
  });

  it("maps legacy hash anchors to review detail tabs", () => {
    expect(resolveReviewDetailTabFromHash("run-explanation")).toBe("findings");
    expect(resolveReviewDetailTabFromHash("#governance-decision")).toBe("decisions-remediation");
    expect(resolveReviewDetailTabFromHash("submitted-architecture")).toBe("architecture");
    expect(resolveReviewDetailTabFromHash("sponsor-handoff")).toBe("review-package");
    expect(resolveReviewDetailTabFromHash("artifacts-exports")).toBe("evidence");
    expect(resolveReviewDetailTabFromHash("unknown-anchor")).toBeNull();
  });

  it("builds shareable tab hrefs with reviewTab query param", () => {
    const href = buildReviewDetailTabHref("run-abc", "evidence");

    expect(href).toBe("/architecture/reviews/run-abc?reviewTab=evidence");
    expect(buildReviewDetailTabHref("run-abc", "findings", { hash: "run-explanation" })).toBe(
      "/architecture/reviews/run-abc?reviewTab=findings#run-explanation",
    );
  });

  it("AO-33: keeps nested review paths for tab hrefs when architecture id is known", () => {
    expect(
      buildReviewDetailTabHref("run-abc", "findings", { architectureId: "architecture-identity-001" }),
    ).toBe("/architecture/architectures/architecture-identity-001/reviews/run-abc?reviewTab=findings");
  });

  it("reads tab ids from href hash or search param", () => {
    expect(readReviewDetailTabFromHref("#run-explanation")).toBe("findings");
    expect(readReviewDetailTabFromHref("/architecture/reviews/run-1?reviewTab=policies")).toBe("policies");
    expect(readReviewDetailTabFromHref("/architecture/reviews/new")).toBeNull();
  });

  it("rewrites flat peer review URLs onto the nested desk when architecture id is known", () => {
    window.history.replaceState({}, "", "/architecture/reviews/run-1");

    writeReviewDetailTabToUrl("findings", {
      runId: "run-1",
      architectureId: "architecture-identity-001",
      findingId: "finding-1",
      hash: "run-detail-first-review-spine-findings",
    });

    expect(window.location.pathname).toBe("/architecture/architectures/architecture-identity-001/reviews/run-1");
    expect(window.location.search).toContain("reviewTab=findings");
    expect(window.location.search).toContain("findingId=finding-1");
    expect(window.location.hash).toBe("#run-detail-first-review-spine-findings");
  });

  it("keeps mute and what-if query params when rewriting a flat peer URL onto the nested desk", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-1?muteFindingId=finding-mute&whatIfIds=finding-a&showMuted=1&evPresentation=outline",
    );

    writeReviewDetailTabToUrl("findings", {
      runId: "run-1",
      architectureId: "architecture-identity-001",
    });

    expect(window.location.pathname).toBe("/architecture/architectures/architecture-identity-001/reviews/run-1");
    expect(window.location.search).toContain("reviewTab=findings");
    expect(window.location.search).toContain("muteFindingId=finding-mute");
    expect(window.location.search).toContain("whatIfIds=finding-a");
    expect(window.location.search).toContain("showMuted=1");
    expect(window.location.search).toContain("evPresentation=outline");
  });

  it("writes and reads reviewTab from the browser location without navigation", () => {
    window.history.replaceState({}, "", "/architecture/reviews/run-1?reviewTab=overview");
    const replaceStateSpy = vi.spyOn(window.history, "replaceState");

    writeReviewDetailTabToUrl("findings");

    expect(replaceStateSpy).toHaveBeenCalled();
    expect(readReviewDetailTabFromWindowLocation()).toBe("findings");
    expect(window.location.search).toContain("reviewTab=findings");
  });

  it("writes only findingId without rewriting reviewTab", () => {
    window.history.replaceState({}, "", "/architecture/reviews/run-1?reviewTab=overview&findingId=stale");
    const replaceStateSpy = vi.spyOn(window.history, "replaceState");

    writeReviewDetailFindingIdToUrl(null);

    expect(replaceStateSpy).toHaveBeenCalled();
    expect(window.location.search).toBe("?reviewTab=overview");
  });

  it("rewrites flat peer URLs onto the nested desk when setting findingId with architecture context", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-1?reviewTab=findings&muteFindingId=finding-mute",
    );

    writeReviewDetailFindingIdToUrl("finding-1", {
      runId: "run-1",
      architectureId: "architecture-identity-001",
    });

    expect(window.location.pathname).toBe("/architecture/architectures/architecture-identity-001/reviews/run-1");
    expect(window.location.search).toContain("reviewTab=findings");
    expect(window.location.search).toContain("findingId=finding-1");
    expect(window.location.search).toContain("muteFindingId=finding-mute");
  });

  it("clears legacy diagramFindingId when clearing finding selection", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-1?reviewTab=overview&diagramFindingId=stale",
    );
    const replaceStateSpy = vi.spyOn(window.history, "replaceState");

    writeReviewDetailFindingIdToUrl(null);

    expect(replaceStateSpy).toHaveBeenCalled();
    expect(window.location.search).toBe("?reviewTab=overview");
  });

  it("skips replaceState when the href is already committed", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-1?reviewTab=overview&findingId=stale-missing",
    );
    const replaceStateSpy = vi.spyOn(window.history, "replaceState");
    const dispatchEventSpy = vi.spyOn(window, "dispatchEvent");

    writeReviewDetailTabToUrl("overview", { findingId: "stale-missing" });

    expect(replaceStateSpy).not.toHaveBeenCalled();
    expect(dispatchEventSpy).not.toHaveBeenCalled();
  });


  it("clears legacy diagramFindingId when tab navigation clears finding selection", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-1?reviewTab=findings&diagramFindingId=stale-alias",
    );
    const replaceStateSpy = vi.spyOn(window.history, "replaceState");

    writeReviewDetailTabToUrl("overview", { findingId: null });

    expect(replaceStateSpy).toHaveBeenCalled();
    expect(window.location.search).toContain("reviewTab=overview");
    expect(window.location.search).not.toContain("diagramFindingId=");
    expect(window.location.search).not.toContain("findingId=");
  });
  it("prefers hash-mapped tabs when reading from window location", () => {
    window.history.replaceState({}, "", "/architecture/reviews/run-1?reviewTab=overview#run-explanation");

    expect(readReviewDetailTabFromWindowLocation()).toBe("findings");
  });


  it("hydrates finding selection from legacy diagramFindingId when findingId is absent", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-1?reviewTab=findings&diagramFindingId=finding-legacy",
    );

    expect(readReviewDetailFindingIdFromWindowLocation()).toBe("finding-legacy");
  });

  it("maps legacy archTab params when reviewTab is absent", () => {
    expect(resolveReviewDetailTabFromLocation(null, "diagram")).toBe("architecture");
    expect(resolveReviewDetailTabFromLocation(null, "governance")).toBe("policies");
  });
});

afterEach(() => {
  window.history.replaceState({}, "", "/");
});
