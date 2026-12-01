import { beforeEach, describe, expect, it, vi } from "vitest";

const setUserFirstSessionPurpose = vi.hoisted(() => vi.fn(async () => undefined));
const setUserWorkspaceMode = vi.hoisted(() => vi.fn(async () => undefined));
const visitSampleWorkspaceScope = vi.hoisted(() => vi.fn(() => ({})));

vi.mock("@/lib/api/user-preferences", () => ({
  setUserFirstSessionPurpose,
  setUserWorkspaceMode,
}));

vi.mock("@/lib/operator/operator-scope-actions", () => ({
  visitSampleWorkspaceScope,
}));

import { beginLiveSeatTrainingWalkthroughFromHome } from "./live-seat-training-walkthrough-from-home";

describe("beginLiveSeatTrainingWalkthroughFromHome (LS-012)", () => {
  beforeEach(() => {
    setUserFirstSessionPurpose.mockClear();
    setUserWorkspaceMode.mockClear();
    visitSampleWorkspaceScope.mockClear();
    setUserWorkspaceMode.mockResolvedValue(undefined);
    setUserFirstSessionPurpose.mockResolvedValue(undefined);
  });

  it("does not persist training purpose when workspace mode update fails", async () => {
    setUserWorkspaceMode.mockRejectedValue(new Error("preferences unavailable"));

    await expect(beginLiveSeatTrainingWalkthroughFromHome()).rejects.toThrow("preferences unavailable");

    expect(setUserFirstSessionPurpose).not.toHaveBeenCalled();
    expect(visitSampleWorkspaceScope).not.toHaveBeenCalled();
  });

  it("persists training purpose only after guided mode and sample visit", async () => {
    const order: string[] = [];

    setUserWorkspaceMode.mockImplementation(async () => {
      order.push("mode");
    });
    visitSampleWorkspaceScope.mockImplementation(() => {
      order.push("visit");

      return {};
    });
    setUserFirstSessionPurpose.mockImplementation(async () => {
      order.push("purpose");
    });

    await beginLiveSeatTrainingWalkthroughFromHome();

    expect(order).toEqual(["mode", "visit", "purpose"]);
    expect(setUserFirstSessionPurpose).toHaveBeenCalledWith("training");
  });
});
