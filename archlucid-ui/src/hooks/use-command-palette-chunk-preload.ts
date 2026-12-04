"use client";

import { useEffect } from "react";

import { preloadCommandPaletteChunk } from "@/components/CommandPaletteLazy";
import { palettePressUsesPaletteModifier } from "@/components/CommandPalette";
import { hasMountedCommandPaletteKeyboardOwner, requestCommandPaletteOpen } from "@/lib/command-palette-open-intent";
import { getKeyboardEventDialog } from "@/lib/keyboard-event-scope";

/** Open the command palette on first Ctrl+K / ⌘K and warm its chunk (LD-08). */
export function useCommandPaletteChunkPreload(): void {
  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (
        event.key?.toLowerCase() !== "k"
        || event.defaultPrevented || event.isComposing || event.repeat
        || getKeyboardEventDialog(event.target) !== null
        || hasMountedCommandPaletteKeyboardOwner()
      ) {
        return;
      }

      if (!palettePressUsesPaletteModifier(event, event.target)) {
        return;
      }

      event.preventDefault();
      requestCommandPaletteOpen();
    }

    window.addEventListener("keydown", onKeyDown);

    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);
}

export { preloadCommandPaletteChunk };
