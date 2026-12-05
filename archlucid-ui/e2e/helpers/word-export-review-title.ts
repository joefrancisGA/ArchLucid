import { unzipSync } from "fflate";

export function readMainWordDocument(bytes: Uint8Array): string {
  const document = unzipSync(bytes)["word/document.xml"];
  if (!document?.length) throw new Error("Word export has no main document.");
  return new TextDecoder("utf-8", { fatal: true }).decode(document);
}

/** This function is also serialized into the browser by Playwright. Keep it self-contained. */
export function wordDocumentContainsReviewTitle(
  { documentXml, expectedName }: { documentXml: string; expectedName: string },
  parser = new DOMParser(),
): boolean {
  const word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
  const document = parser.parseFromString(documentXml, "application/xml");
  const root = document.documentElement;
  if (!expectedName || root?.namespaceURI !== word || root.localName !== "document") return false;
  const body = Array.from(root.children).find(node => node.namespaceURI === word && node.localName === "body");
  if (!body) return false;

  // The standard board cover renders the stored system name as a paragraph.
  // Demo exports may append their existing "(DEMO)" label to that paragraph.
  return Array.from(body.getElementsByTagNameNS(word, "p")).some(paragraph => {
    const title = Array.from(paragraph.getElementsByTagNameNS(word, "t"))
      .map(text => text.textContent ?? "").join("").trim();
    return title === expectedName || title === `${expectedName} (DEMO)`;
  });
}
