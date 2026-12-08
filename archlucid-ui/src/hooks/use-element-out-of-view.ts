"use client";

import { useEffect, useState, type RefObject } from "react";

/**
 * Returns true when the observed element is not intersecting the viewport.
 * Falls back to false when IntersectionObserver is unavailable (e.g. jsdom).
 */
export function useElementOutOfView(
  elementRef: RefObject<HTMLElement | null>,
  enabled: boolean,
): boolean {
  const [isOutOfView, setIsOutOfView] = useState(false);
  const [observedElement, setObservedElement] = useState<HTMLElement | null>(null);

  useEffect(() => {
    if (!enabled) {
      setObservedElement(null);

      return;
    }

    let cancelled = false;
    let frameId = 0;

    const syncObservedElement = () => {
      if (cancelled) {
        return;
      }

      const next = elementRef.current;

      setObservedElement((current) => (current === next ? current : next));

      if (next === null) {
        frameId = requestAnimationFrame(syncObservedElement);
      }
    };

    syncObservedElement();

    return () => {
      cancelled = true;
      cancelAnimationFrame(frameId);
    };
  }, [elementRef, enabled]);

  useEffect(() => {
    if (!enabled) {
      setIsOutOfView(false);

      return;
    }

    if (observedElement === null) {
      setIsOutOfView(false);

      return;
    }

    if (typeof IntersectionObserver === "undefined") {
      setIsOutOfView(false);

      return;
    }

    const observer = new IntersectionObserver(
      (entries) => {
        const entry = entries[0];

        if (entry === undefined) {
          return;
        }

        setIsOutOfView(!entry.isIntersecting);
      },
      { threshold: 0 },
    );

    observer.observe(observedElement);

    return () => {
      observer.disconnect();
    };
  }, [observedElement, enabled]);

  return isOutOfView;
}