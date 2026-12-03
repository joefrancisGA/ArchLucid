/** Dialog-local keys must not be interpreted as background page commands. */
export function getKeyboardEventDialog(target: EventTarget | null): Element | null {
  return target instanceof Element
    ? target.closest('[role="dialog"], [role="alertdialog"], dialog[open]')
    : null;
}

export function isUnclaimedEscape(event: KeyboardEvent): boolean {
  return event.key === "Escape"
    && !event.defaultPrevented && !event.isComposing && !event.repeat
    && !event.altKey && !event.ctrlKey && !event.metaKey && !event.shiftKey;
}
