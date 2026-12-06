import { act, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { AppShellSyncCommandPaletteHost } from "./AppShellSyncCommandPaletteHost";

const mocks = vi.hoisted(() => ({ load: vi.fn(), report: vi.fn(), listener: vi.fn() }));
vi.mock("@/components/CommandPaletteLazy", () => ({
  CommandPalette: () => <div data-testid="palette-host" />,
  preloadCommandPaletteChunk: mocks.load,
}));
vi.mock("@/hooks/use-command-palette-chunk-preload", () => ({
  useCommandPaletteChunkPreload: mocks.listener,
}));
vi.mock("@/lib/error-telemetry", () => ({ reportClientError: mocks.report }));

describe("AppShellSyncCommandPaletteHost preload", () => {
  it("reports a warm-up failure without removing the mounted palette or shortcut listener", async () => {
    const warmup = Promise.withResolvers<never>();
    mocks.load.mockReturnValueOnce(warmup.promise);
    render(<AppShellSyncCommandPaletteHost />);
    expect(mocks.load).toHaveBeenCalledOnce();
    const failure = new Error("Loading chunk command-palette failed");
    await act(async () => warmup.reject(failure));
    expect(mocks.report).toHaveBeenCalledWith(failure, { source: "command-palette-preload" });
    expect(mocks.listener).toHaveBeenCalled();
    expect(screen.getByTestId("palette-host")).toBeInTheDocument();
  });
});
