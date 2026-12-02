import { beforeEach, describe, expect, it, vi } from "vitest";

import { writeOperatorScopeToStorage } from "@/lib/operator/operator-scope-storage";

import { downloadLearningPlanningReportMarkdown } from "./learning-planning-report-download";

describe("learning-planning-report-download", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it("forwards operator scope headers on markdown export download", async () => {
    const tenantId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    const workspaceId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    const projectId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
    writeOperatorScopeToStorage({ tenantId, workspaceId, projectId });

    const fetchMock = vi.fn(async () => new Response("# report", { status: 200, headers: { "Content-Type": "text/markdown; charset=utf-8" } }));
    vi.stubGlobal("fetch", fetchMock);
    vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:mock");
    vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});

    const anchor = document.createElement("a");
    anchor.click = vi.fn();
    vi.spyOn(document, "createElement").mockReturnValue(anchor);

    await downloadLearningPlanningReportMarkdown();

    expect(fetchMock).toHaveBeenCalledOnce();
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/proxy/v1/learning/report/file?format=markdown");
    const headers = new Headers(init.headers);
    expect(headers.get("x-tenant-id")).toBe(tenantId);
    expect(headers.get("x-workspace-id")).toBe(workspaceId);
    expect(headers.get("x-project-id")).toBe(projectId);

    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("does not save application/pdf as the improvement planning markdown export", async () => {
    const fetchMock = vi.fn(async () =>
      new Response("%PDF", {
        status: 200,
        headers: { "Content-Type": "application/pdf" },
      }),
    );
    vi.stubGlobal("fetch", fetchMock);
    const createObjectUrl = vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:mock");

    await expect(downloadLearningPlanningReportMarkdown()).rejects.toThrow(/unexpected content type/i);

    expect(createObjectUrl).not.toHaveBeenCalled();
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });
});
