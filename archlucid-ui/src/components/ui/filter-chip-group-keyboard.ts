import { isTabsKeyboardMove, resolveNextTabIndex } from "@/components/ui/tabs-keyboard";

export function collectFilterChipFocusables(container: HTMLElement): readonly HTMLElement[] {
  return Array.from(container.querySelectorAll<HTMLElement>("a[href], button:not(:disabled)"))
    .filter((element) => element.tabIndex >= 0 && element.getAttribute("aria-disabled") !== "true");
}

export function focusFilterChipAtIndex(container: HTMLElement, index: number): void {
  const focusables = collectFilterChipFocusables(container);

  if (index < 0 || index >= focusables.length) {
    return;
  }

  focusables[index]?.focus();
}

/** Arrow-key roving focus for `role="group"` filter chip rows (TB-667 follow-on). */
export function handleFilterChipGroupKeyDown(
  event: React.KeyboardEvent<HTMLElement>,
  container: HTMLElement,
): void {
  if (event.defaultPrevented || event.nativeEvent.isComposing || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey ||
      !isTabsKeyboardMove(event.key)) {
    return;
  }

  const focusables = collectFilterChipFocusables(container);

  const currentIndex = focusables.indexOf(container.ownerDocument.activeElement as HTMLElement);
  if (currentIndex < 0) {
    return;
  }

  const nextIndex = resolveNextTabIndex(
    currentIndex,
    focusables.length,
    event.key,
    "horizontal",
  );

  if (nextIndex === null) {
    return;
  }

  event.preventDefault();
  focusables[nextIndex]?.focus();
}
