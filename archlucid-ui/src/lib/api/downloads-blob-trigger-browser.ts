import { captureTraceContextFromResponse } from "@/lib/correlation";
import { applyCorrelationHeaders } from "./http";

export async function fetchBrowserDownload(
  url: string,
  init: RequestInit,
): Promise<{ response: Response; correlationId: string }> {
  const { headers, correlationId } = applyCorrelationHeaders(new Headers(init.headers));
  const response = await fetch(url, { ...init, headers });
  captureTraceContextFromResponse(response);

  return { response, correlationId };
}

function normalizeParsedDownloadFilename(value: string | null | undefined): string | null {
  const trimmed = value?.trim();

  if (trimmed === undefined || trimmed.length === 0) {
    return null;
  }

  return trimmed;
}

export function parseFilenameFromContentDisposition(header: string | null): string | null {
  if (!header) {
    return null;
  }

  let fallback: string | null = null;
  const parameters = /(?:^|;)\s*([^=;\s]+)\s*=\s*("(?:[^"\\]|\\.)*"|[^;]*)/g;

  for (const [, key, rawValue] of header.matchAll(parameters)) {
    const name = key.toLowerCase();
    const value = rawValue.trim();

    if (name === "filename*") {
      // The server's UTF-8 name takes precedence over the legacy ASCII fallback.
      const encoded = /^UTF-8'[a-z0-9-]*'(.+)$/i.exec(value)?.[1];
      if (encoded !== undefined) {
        try {
          const decoded = normalizeParsedDownloadFilename(decodeURIComponent(encoded));
          if (decoded !== null) return decoded;
        } catch {
          // An unusable extended value must not hide a valid plain filename.
        }
      }
    } else if (name === "filename" && fallback === null) {
      const plain = value.startsWith('"') && value.endsWith('"')
        ? value.slice(1, -1).replace(/\\(["\\])/g, "$1")
        : value;
      fallback = normalizeParsedDownloadFilename(plain);
    }
  }

  return fallback;
}

export async function triggerBrowserBlobDownload(blob: Blob, fileName: string): Promise<void> {
  const objectUrl = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = objectUrl;
  a.download = fileName;
  a.click();
  URL.revokeObjectURL(objectUrl);
}
