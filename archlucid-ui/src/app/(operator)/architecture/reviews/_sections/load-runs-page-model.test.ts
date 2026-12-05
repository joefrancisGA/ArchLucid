import { beforeEach, describe, expect, it, vi } from "vitest";

import { shouldListReviewsAcrossProjectSlugs } from "@/lib/api";

vi.mock("@/lib/api/reviews-paged-inventory", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/api/reviews-paged-inventory")>();

  return {
    ...actual,
    fetchPagedReviewsInventory: vi.fn(),
  };
});

vi.mock("@/lib/server-run-scope", () => ({
  resolveServerScopeHeadersForProject: vi.fn(async () => ({})),
}));

import { fetchPagedReviewsInventory } from "@/lib/api/reviews-paged-inventory";

import { tryStaticDemoRunSummariesPaged } from "@/lib/operator/operator-static-demo";

vi.mock("@/lib/operator/operator-static-demo", async (importOriginal) => ({
  ...await importOriginal<typeof import("@/lib/operator/operator-static-demo")>(),
  isStaticDemoPayloadFallbackEnabled: () => true,
  tryStaticDemoRunSummariesPaged: vi.fn(() => null),
}));

import { REVIEWS_HUB_DEFAULT_PAGE_SIZE } from "@/lib/inventory-showing-count";

import { fetchReviewsHubPagedInventory, formatRunsPageProjectTitle, loadRunsPageModel } from "./load-runs-page-model";

describe("formatRunsPageProjectTitle", () => {
  it("labels the active project with a clear prefix", () => {
    expect(formatRunsPageProjectTitle("default")).toBe("Project: default");
    expect(formatRunsPageProjectTitle("claims-intake")).toBe("Project: claims-intake");
  });
});

describe("reviews hub project list mode", () => {
  it("uses scope-wide inventory for the default hub URL", () => {
    expect(shouldListReviewsAcrossProjectSlugs(undefined)).toBe(true);
    expect(shouldListReviewsAcrossProjectSlugs("default")).toBe(true);
  });

  it("keeps slug filtering when an explicit projectId is requested", () => {
    expect(shouldListReviewsAcrossProjectSlugs("ArchLucid")).toBe(false);
  });
});

describe("reviews hub default page size (DA-07)", () => {
  it("defaults to 50 reviews per page when pageSize is omitted", () => {
    expect(REVIEWS_HUB_DEFAULT_PAGE_SIZE).toBe(50);
  });
});

describe("fetchReviewsHubPagedInventory", () => {
  beforeEach(() => {
    vi.mocked(fetchPagedReviewsInventory).mockReset();
  });

  it("delegates to fetchPagedReviewsInventory with the hub request shape", async () => {
    vi.mocked(fetchPagedReviewsInventory).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 50, hasMore: false });

    await fetchReviewsHubPagedInventory({
      projectId: "claims-intake",
      page: 1,
      pageSize: 20,
      cursor: undefined,
      scopeHeaders: { "x-tenant-id": "t1" },
      listAcrossProjectSlugs: false,
    });

    expect(fetchPagedReviewsInventory).toHaveBeenCalledWith({
      projectId: "claims-intake",
      page: 1,
      pageSize: 20,
      cursor: undefined,
      scopeHeaders: { "x-tenant-id": "t1" },
    });
  });

  it("uses scope-wide inventory for the default hub request", async () => {
    vi.mocked(fetchPagedReviewsInventory).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 50, hasMore: false });

    await fetchReviewsHubPagedInventory({
      projectId: "default",
      page: 1,
      pageSize: 50,
      cursor: undefined,
      scopeHeaders: { "x-tenant-id": "t1" },
      listAcrossProjectSlugs: true,
    });

    expect(fetchPagedReviewsInventory).toHaveBeenCalledWith({
      projectId: "default",
      page: 1,
      pageSize: 50,
      cursor: undefined,
      scopeHeaders: { "x-tenant-id": "t1" },
    });
  });
});

describe("loadRunsPageModel", () => {
  const sampleRun = { runId: "sample-review", projectId: "default", description: "Sample", createdUtc: "2026-01-01T00:00:00Z" };

  it.each([{ page: "1", cursor: "after-last" }, { page: "2" }])(
    "keeps a failed continuation visible instead of replacing it with a sample",
    async (navigation) => {
      vi.mocked(fetchPagedReviewsInventory).mockRejectedValueOnce(new Error("Review inventory unavailable"));
      vi.mocked(tryStaticDemoRunSummariesPaged).mockReturnValueOnce({ items: [sampleRun], totalCount: 1 });

      const model = await loadRunsPageModel(navigation);

      try {
        expect(model.loadFailure).toMatchObject({ message: expect.stringContaining("Review inventory unavailable") });
        expect(model.runs).toEqual([]);
        expect(model.usedStaticRunsFallback).toBe(false);
      } finally {
        vi.mocked(tryStaticDemoRunSummariesPaged).mockReset().mockReturnValue(null);
      }
    },
  );

  it("does not treat an empty continuation as an empty workspace", async () => {
    vi.mocked(fetchPagedReviewsInventory).mockResolvedValueOnce({
      items: [], totalCount: 0, page: 1, pageSize: 50, hasMore: false,
    });
    vi.mocked(tryStaticDemoRunSummariesPaged).mockReturnValueOnce({ items: [sampleRun], totalCount: 1 });

    try {
      const model = await loadRunsPageModel({ cursor: "after-last" });
      expect(model).toMatchObject({ runs: [], usedStaticRunsFallback: false, welcomeOnboardingEligible: false });
    } finally {
      vi.mocked(tryStaticDemoRunSummariesPaged).mockReset().mockReturnValue(null);
    }
  });

  it("uses a sample only for the empty terminal first page", async () => {
    vi.mocked(tryStaticDemoRunSummariesPaged).mockReturnValue({ items: [sampleRun], totalCount: 1 });
    // The inventory client returns the keyset wire body, which the page loader validates.
    type InventoryResponse = Awaited<ReturnType<typeof fetchPagedReviewsInventory>>;

    const nonTerminalEmptyFirstPage = {
      items: [],
      requestedTake: 50,
      hasMore: true,
      nextCursor: "later",
    } satisfies InventoryResponse;

    const terminalEmptyFirstPage = {
      items: [],
      requestedTake: 50,
      hasMore: false,
    } satisfies InventoryResponse;

    vi.mocked(fetchPagedReviewsInventory)
      .mockResolvedValueOnce(nonTerminalEmptyFirstPage)
      .mockResolvedValueOnce(terminalEmptyFirstPage);

    try {
      expect(await loadRunsPageModel({})).toMatchObject({
        runs: [], nextCursorForClient: "later", usedStaticRunsFallback: false,
      });
      expect(await loadRunsPageModel({})).toMatchObject({
        runs: [expect.objectContaining({ runId: "sample-review" })], usedStaticRunsFallback: true,
      });
    } finally {
      vi.mocked(tryStaticDemoRunSummariesPaged).mockReset().mockReturnValue(null);
    }
  });

  it("reads the first value of repeated navigation parameters", async () => {
    vi.mocked(fetchPagedReviewsInventory).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 50, hasMore: false });
    const frameworkQuery = {
      projectId: ["claims-intake", "default"],
      page: ["1", "2"],
      pageSize: ["20", "30"],
      cursor: ["cursor-current", "cursor-previous"],
    };

    const model = await loadRunsPageModel(frameworkQuery);

    expect(model).toMatchObject({ projectId: "claims-intake", page: 1, pageSize: 20 });
    expect(fetchPagedReviewsInventory).toHaveBeenLastCalledWith({
      projectId: "claims-intake",
      page: 1,
      pageSize: 20,
      cursor: "cursor-current",
      scopeHeaders: {},
    });
  });
});
