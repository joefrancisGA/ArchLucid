import { afterEach, expect, it, vi } from "vitest";

import { flattenNavLinks, NAV_GROUPS } from "@/lib/nav-config";
import { isPathAllowedForProductLine } from "@/lib/product-line/product-line-path-access";

import { metadata, default as PublicIpAssessmentPage } from "./page";

const { resolveProductLine } = vi.hoisted(() => ({ resolveProductLine: vi.fn() }));

vi.mock("@/lib/product-line/resolve-product-line-id-server", () => ({
  resolveProductLineIdForServer: resolveProductLine,
}));
vi.mock("next/navigation", () => ({
  notFound: () => { throw new Error("NEXT_NOT_FOUND"); },
}));
vi.mock("./PublicIpAssessmentClient", () => ({
  PublicIpAssessmentClient: () => null,
}));

afterEach(() => vi.unstubAllEnvs());

it.each([undefined, "false", "1"])("returns Not Found when the UI flag is %s", async (flag) => {
  vi.stubEnv("SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_UI_ENABLED", flag);
  resolveProductLine.mockResolvedValue("security");

  await expect(PublicIpAssessmentPage({ searchParams: Promise.resolve({}) })).rejects.toThrow("NEXT_NOT_FOUND");
  expect(resolveProductLine).not.toHaveBeenCalled();
});

it("rejects Architecture even when the preview flag is set", async () => {
  vi.stubEnv("SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_UI_ENABLED", "true");
  resolveProductLine.mockResolvedValue("architecture");

  await expect(PublicIpAssessmentPage({ searchParams: Promise.resolve({}) })).rejects.toThrow("NEXT_NOT_FOUND");
});

it("provides a SecureNow-only direct link without adding navigation or indexing", async () => {
  vi.stubEnv("SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_UI_ENABLED", "true");
  resolveProductLine.mockResolvedValue("security");
  const snapshotId = "0ac0aa42-69dc-4d01-851d-7f26b1eac7f2";
  const path = "/security/public-ip-assessment";

  const page = await PublicIpAssessmentPage({ searchParams: Promise.resolve({ snapshotId }) });

  expect(page.props.initialSnapshotId).toBe(snapshotId);
  expect(metadata.robots).toEqual({ index: false, follow: false });
  expect(isPathAllowedForProductLine(path, "security")).toBe(true);
  expect(isPathAllowedForProductLine(path, "architecture")).toBe(false);
  expect(flattenNavLinks(NAV_GROUPS).some((link) => link.href === path)).toBe(false);
});

it("does not select a snapshot when the URL supplies conflicting snapshot parameters", async () => {
  vi.stubEnv("SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_UI_ENABLED", "true");
  resolveProductLine.mockResolvedValue("security");
  const page = await PublicIpAssessmentPage({
    searchParams: Promise.resolve({ snapshotId: ["first", "second"] }),
  });

  expect(page.props.initialSnapshotId).toBe("");
});
