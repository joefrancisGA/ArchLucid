"use client";

import type { RefObject } from "react";
import { useEffect } from "react";

import { getKeyboardEventDialog } from "@/lib/keyboard-event-scope";

const FOCUSABLE_SELECTOR = "a[href], button, textarea, input, select, [tabindex]";

function tabbables(root: HTMLElement): HTMLElement[] {
  return [...root.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR)].filter(
    (element) => element.tabIndex >= 0
      && !element.matches(':disabled, input[type="hidden"]')
      && element.closest('[hidden], [inert], [aria-hidden="true"]') === null
      && element.getClientRects().length > 0
      && element.ownerDocument.defaultView?.getComputedStyle(element).visibility === "visible",
  );
}

/**
 * Keeps keyboard focus cycling inside {@link containerRef} while {@link active}.
 * Saves the previously focused element and restores it on deactivate.
 */
export function useFocusTrap(containerRef: RefObject<HTMLElement | null>, active: boolean): void {
  useEffect(() => {
    if (!active) {
      return;
    }

    const root = containerRef.current;
    if (root === null) {
      return;
    }

    const previous =
      document.activeElement instanceof HTMLElement && !root.contains(document.activeElement)
        ? document.activeElement
        : null;

    const elements = tabbables(root);
    const first = elements[0];

    first?.focus();

    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key !== "Tab" || e.defaultPrevented || e.isComposing || e.altKey || e.ctrlKey || e.metaKey) {
        return;
      }

      const dialog = getKeyboardEventDialog(e.target);
      if (dialog !== null && !dialog.contains(root)) {
        return;
      }

      const list = tabbables(root);
      if (list.length === 0) {
        return;
      }

      const firstFocusable = list[0];
      const lastFocusable = list[list.length - 1];
      const current = document.activeElement;

      if (e.shiftKey) {
        if (current === firstFocusable || !root.contains(current)) {
          e.preventDefault();

          lastFocusable.focus();
        }

        return;
      }

      if (current === lastFocusable || !root.contains(current)) {
        e.preventDefault();

        firstFocusable.focus();
      }
    };

    document.addEventListener("keydown", onKeyDown);

    return () => {
      document.removeEventListener("keydown", onKeyDown);

      if (previous !== null && document.contains(previous)) {
        previous.focus();
      }
    };
  }, [active, containerRef]);
}
