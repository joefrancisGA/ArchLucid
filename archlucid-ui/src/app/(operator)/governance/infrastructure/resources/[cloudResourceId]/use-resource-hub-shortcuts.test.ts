import { fireEvent, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { useResourceHubShortcuts } from "./use-resource-hub-shortcuts";

const push = vi.hoisted(() => vi.fn());

vi.mock("next/navigation", () => ({ useRouter: () => ({ push }) }));

describe("resource hub keyboard sequence", () => {
  it("requires adjacent G and E keys before returning to Explorer", () => {
    const explorerHref = "/governance/infrastructure/resources?workQueue=changes";
    renderHook(() => useResourceHubShortcuts({ explorerHref, setActiveTab: vi.fn() }));

    fireEvent.keyDown(window, { key: "g" });
    fireEvent.keyDown(window, { key: "x" });
    fireEvent.keyDown(window, { key: "e" });
    expect(push).not.toHaveBeenCalled();

    fireEvent.keyDown(window, { key: "g" });
    fireEvent.keyDown(window, { key: "e" });
    expect(push).toHaveBeenCalledExactlyOnceWith(explorerHref);
  });
});
