"use client";

import { useEffect, useState, type ReactNode } from "react";

import type { KeyboardShortcutProviderProps } from "@/components/KeyboardShortcutProvider";
import { reportClientError } from "@/lib/error-telemetry";
import { importDeferredChunkWithRetry } from "@/lib/import-deferred-chunk-with-retry";

/** Deferred Shift+? help dialog only — navigation chords mount sync in AppShellClient (PT-09). */
export function AppShellKeyboardShortcutBoundary(
  props: KeyboardShortcutProviderProps,
): React.JSX.Element {
  const [Provider, setProvider] = useState<
    ((boundaryProps: KeyboardShortcutProviderProps) => ReactNode) | null
  >(null);

  useEffect(() => {
    let canceled = false;
    void importDeferredChunkWithRetry(() => import("@/components/KeyboardShortcutProvider"))
      .then((module) => {
        if (!canceled) {
          setProvider(() => module.KeyboardShortcutProvider);
        }
      })
      .catch((error: unknown) => {
        if (!canceled) {
          reportClientError(error instanceof Error ? error : new Error("Keyboard shortcut help could not be loaded."), {
            source: "keyboard-shortcut-help-chunk",
          });
        }
      });

    return () => { canceled = true; };
  }, []);

  return (
    <>
      {props.children}
      {Provider === null ? null : <Provider onHelpRequested={props.onHelpRequested}>{null}</Provider>}
    </>
  );
}
