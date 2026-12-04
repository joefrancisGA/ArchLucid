"use client";

import { useEffect } from "react";

import { FOCUS_GLOBAL_SEARCH_EVENT } from "@/components/GlobalSearchBar";
import { getKeyboardEventDialog } from "@/lib/keyboard-event-scope";

function isEditableTarget(target: EventTarget | null): boolean {
  if (!(target instanceof HTMLElement)) {
    return false;
  }

  const tag = target.tagName;

  if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") {
    return true;
  }

  if (target.isContentEditable) {
    return true;
  }

  return false;
}

/** Press `/` (outside text fields) to focus the operator global search input. */
export function useSearchShortcut(): void {
  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (event.key !== "/" || event.defaultPrevented || event.isComposing || event.repeat) {
        return;
      }

      if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) {
        return;
      }

      if (isEditableTarget(event.target) || getKeyboardEventDialog(event.target) !== null) {
        return;
      }

      event.preventDefault();
      window.dispatchEvent(new Event(FOCUS_GLOBAL_SEARCH_EVENT));
    }

    window.addEventListener("keydown", onKeyDown);

    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);
}
