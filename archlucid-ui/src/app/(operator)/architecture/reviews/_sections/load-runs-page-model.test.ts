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
    vi.mocked(fetchPagedReviewsInventory).mockResolvedValue({ items: [], totalCount: 0 });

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
    vi.mocked(fetchPagedReviewsInventory).mockResolvedValue({ items: [], totalCount: 0 });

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
  it("reads the first value of repeated navigation parameters", async () => {
    vi.mocked(fetchPagedReviewsInventory).mockResolvedValue({ items: [], totalCount: 0 });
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
