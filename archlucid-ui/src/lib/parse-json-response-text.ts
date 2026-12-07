/** Parses JSON response text; returns null when the body is empty, whitespace-only, or not JSON. */
export function tryParseJsonResponseText<T>(text: string): T | null {
  const trimmed = text.trim();

  if (trimmed.length === 0) {
    return null;
  }

  try {
    return JSON.parse(trimmed) as T;
  } catch {
    // A 200 login HTML page or truncated body must not escape as SyntaxError.
    return null;
  }
}
