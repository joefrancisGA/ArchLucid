import { describe, expect, it } from "vitest";

import { parseFilenameFromContentDisposition } from "./downloads-blob-trigger-browser";

describe("parseFilenameFromContentDisposition", () => {
  it("decodes an RFC 5987 filename* when no quoted filename is present", () => {
    const header = String.raw`attachment; filename*=UTF-8''report%20name.pdf`;

    expect(parseFilenameFromContentDisposition(header)).toBe("report name.pdf");
  });

  it.each([
    [`attachment; filename="cafe-report.pdf"; filename*=UTF-8''Caf%C3%A9%20%F0%9F%93%84.pdf`, "Café 📄.pdf"],
    [`attachment; filename*=UTF-8'fr'Caf%C3%A9.pdf; filename="cafe-report.pdf"`, "Café.pdf"],
    [`attachment; filename="fallback.pdf"; filename*=UTF-8''%E2%82.pdf`, "fallback.pdf"],
  ])("prefers a usable UTF-8 name and keeps the legacy name as fallback (%s)", (header, name) => {
    expect(parseFilenameFromContentDisposition(header)).toBe(name);
  });

  it("stops an unquoted legacy filename at the next semicolon", () => {
    const header = "attachment; filename=report.pdf; size=123";

    expect(parseFilenameFromContentDisposition(header)).toBe("report.pdf");
  });


  it("returns null for an empty quoted filename", () => {
    expect(parseFilenameFromContentDisposition('attachment; filename=""')).toBeNull();
  });

  it("returns null for a whitespace-only quoted filename", () => {
    expect(parseFilenameFromContentDisposition('attachment; filename="   "')).toBeNull();
  });
});
