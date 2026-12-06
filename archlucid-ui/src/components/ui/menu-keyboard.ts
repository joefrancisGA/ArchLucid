import type { KeyboardEvent } from "react";

function menuItems(menu: HTMLElement): HTMLElement[] {
  return Array.from(menu.querySelectorAll<HTMLElement>('[role="menuitem"]'))
    .filter((item) => item.closest('[role="menu"]') === menu && !item.matches(":disabled"));
}

export function focusMenuEdge(menu: HTMLElement | null, edge: "first" | "last"): void {
  if (!menu) return;
  const items = menuItems(menu);
  items[edge === "first" ? 0 : items.length - 1]?.focus();
}

export function handleMenuItemKeyDown(event: KeyboardEvent<HTMLElement>): void {
  if (event.defaultPrevented || event.nativeEvent.isComposing || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
  const items = menuItems(event.currentTarget);
  const index = items.findIndex((item) => item === event.target);
  if (index === -1) return;

  let next: number;
  switch (event.key) {
    case "ArrowDown": next = (index + 1) % items.length; break;
    case "ArrowUp": next = (index + items.length - 1) % items.length; break;
    case "Home": next = 0; break;
    case "End": next = items.length - 1; break;
    case " ":
      // Menu links activate on Space as well as their native Enter.
      if (items[index].matches('a[href]:not([aria-disabled="true"])')) {
        event.preventDefault();
        items[index].click();
      }
      return;
    default: return;
  }
  event.preventDefault();
  items[next].focus();
}
