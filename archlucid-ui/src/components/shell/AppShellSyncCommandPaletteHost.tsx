"use client";

import { useEffect } from "react";

import { CommandPalette, preloadCommandPaletteChunk } from "@/components/CommandPaletteLazy";
import { useCommandPaletteChunkPreload } from "@/hooks/use-command-palette-chunk-preload";
import { reportClientError } from "@/lib/error-telemetry";

/**
 * Mounts the command palette outside deferred top-bar chrome so Ctrl+K opens on first keydown (LD-08).
 * The visible header trigger dispatches {@link OPEN_COMMAND_PALETTE_EVENT}; this host owns the dialog.
 */
export function AppShellSyncCommandPaletteHost(): React.JSX.Element {
  useCommandPaletteChunkPreload();

  useEffect(() => {
    void preloadCommandPaletteChunk().catch((error: unknown) => {
      reportClientError(error instanceof Error ? error : new Error("Command palette preload failed."), {
        source: "command-palette-preload",
      });
    });
  }, []);

  return <CommandPalette showTrigger={false} />;
}
