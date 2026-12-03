"use client";

import { useCallback, useEffect, useRef, useState } from "react";

type CopyFeedback = "idle" | "copied" | "failed";

/** The latest copy attempt owns the announcement, including a durable manual-copy hint. */
export function useSetupTemplateCopy(value: string, successDurationMs: number) {
  const [copyFeedback, setCopyFeedback] = useState<CopyFeedback>("idle");
  const attempt = useRef(0);
  const timeout = useRef<number | undefined>(undefined);

  useEffect(() => () => {
    attempt.current += 1;
    window.clearTimeout(timeout.current);
  }, []);

  const copy = useCallback(async () => {
    const current = ++attempt.current;
    window.clearTimeout(timeout.current);
    setCopyFeedback("idle");

    try {
      await navigator.clipboard.writeText(value);

      if (current !== attempt.current) {
        return;
      }

      setCopyFeedback("copied");
      timeout.current = window.setTimeout(() => setCopyFeedback("idle"), successDurationMs);
    } catch {
      if (current === attempt.current) {
        setCopyFeedback("failed");
      }
    }
  }, [successDurationMs, value]);

  return { copy, copyFeedback };
}
