import type { KeyboardEvent } from "react";

/** For radio cards that immediately select a local choice, not actions that open a dialog. */
export function handleRadioCardKeyDown(event: KeyboardEvent<HTMLElement>): void {
  if (event.defaultPrevented || event.nativeEvent.isComposing || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) {
    return;
  }
  const offset =
    event.key === "ArrowRight" || event.key === "ArrowDown" ? 1
      : event.key === "ArrowLeft" || event.key === "ArrowUp" ? -1
      : 0;
  if (offset === 0) return;

  const group = event.currentTarget;
  const radios = Array.from(group.querySelectorAll<HTMLButtonElement>(
    'button[role="radio"]:not(:disabled):not([aria-disabled="true"])',
  )).filter((radio) => radio.closest('[role="radiogroup"]') === group);
  const index = radios.findIndex((radio) => radio === event.target);
  if (index < 0) return;

  event.preventDefault();
  const next = radios[(index + offset + radios.length) % radios.length];
  if (next === radios[index]) return;
  next.focus();
  next.click();
}
