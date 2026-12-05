/** A copy only succeeded if the browser confirmed the clipboard write. */
export async function tryCopyText(value: string): Promise<boolean> {
  try {
    const clipboard = globalThis.navigator?.clipboard;
    if (typeof clipboard?.writeText !== "function") {
      return false;
    }
    await clipboard.writeText(value);
    return true;
  } catch {
    return false;
  }
}
