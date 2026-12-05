"use client";

import { useEffect, useState } from "react";

/** Optional first-visit decoration. Glossary content never depends on browser storage. */
export function useGlossaryFirstSessionPulse(storageKey: string, enabled: boolean): boolean {
  const [pulsingKey, setPulsingKey] = useState<string | null>(null);

  useEffect(() => {
    setPulsingKey(null);
    if (!enabled) {
      return;
    }

    try {
      const storage = window.sessionStorage;
      if (storage.getItem(storageKey) === "1") {
        return;
      }
      storage.setItem(storageKey, "1");
    } catch {
      // Storage is optional. Skip the pulse and leave the definition available.
      return;
    }

    setPulsingKey(storageKey);
    const timer = window.setTimeout(() => setPulsingKey(null), 1600);
    return () => window.clearTimeout(timer);
  }, [enabled, storageKey]);

  return enabled && pulsingKey === storageKey;
}
