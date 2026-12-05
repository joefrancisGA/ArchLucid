import { afterEach, expect, it, vi } from "vitest";
import { tryCopyText } from "./try-copy-text";

const clipboardDescriptor = Object.getOwnPropertyDescriptor(navigator, "clipboard");
afterEach(() => {
  if (clipboardDescriptor) Object.defineProperty(navigator, "clipboard", clipboardDescriptor);
  else Reflect.deleteProperty(navigator, "clipboard");
});

it("returns false instead of throwing when the browser rejects the copy", async () => {
  const writeText = vi.fn().mockRejectedValue(new DOMException("Clipboard denied", "NotAllowedError"));
  Object.defineProperty(navigator, "clipboard", { value: { writeText }, configurable: true });
  await expect(tryCopyText("example text")).resolves.toBe(false);
  expect(writeText).toHaveBeenCalledExactlyOnceWith("example text");
});

it("returns false when the Clipboard API is unavailable", async () => {
  Reflect.deleteProperty(navigator, "clipboard");
  await expect(tryCopyText("example text")).resolves.toBe(false);
});

it("returns false when clipboard.writeText is not a function", async () => {
  Object.defineProperty(navigator, "clipboard", { value: { writeText: null }, configurable: true });
  await expect(tryCopyText("example text")).resolves.toBe(false);
});

it("returns true when the browser accepts the copy", async () => {
  const writeText = vi.fn().mockResolvedValue(undefined);
  Object.defineProperty(navigator, "clipboard", { value: { writeText }, configurable: true });

  await expect(tryCopyText("example text")).resolves.toBe(true);
  expect(writeText).toHaveBeenCalledExactlyOnceWith("example text");
});
