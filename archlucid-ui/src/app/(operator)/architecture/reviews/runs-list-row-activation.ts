/** Returns true when a row click/keyboard event originated from nested controls, not the row shell. */
export function shouldIgnoreRunsListRowActivation(target: EventTarget | null): boolean {
  // `Element` is a DOM global and may be undefined in non-DOM runtimes (e.g. SSR/Node/tests).
  if (typeof Element === "undefined") {
    return false;
  }

  if (!(target instanceof Element)) {
    return false;
  }

  if (target.closest("a") !== null) {
    return true;
  }

  if (target.closest('input[type="checkbox"]') !== null) {
    return true;
  }

  if (target.closest("button") !== null) {
    return true;
  }

  if (target.closest("summary") !== null) {
    return true;
  }

  return false;
}
