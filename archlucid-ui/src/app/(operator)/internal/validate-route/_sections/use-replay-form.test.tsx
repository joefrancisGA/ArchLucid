import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useReplayForm } from "./use-replay-form";

const replaceMock = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: replaceMock }),
  useSearchParams: () =>
    new URLSearchParams("runId=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa&mode=modify&replayModifyConfirm=1"),
}));

describe("useReplayForm", () => {
  beforeEach(() => {
    replaceMock.mockClear();
  });

  it("preserves replayModifyConfirm hydration on initial mount", async () => {
    const { result } = renderHook(() => useReplayForm());

    await waitFor(() => {
      expect(result.current.modifyConfirmed).toBe(true);
    });

    expect(replaceMock).not.toHaveBeenCalledWith(expect.stringContaining("replayModifyConfirm="), expect.anything());
  });
});