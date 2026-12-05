import assert from "node:assert/strict";
import { after, test } from "node:test";
import { strToU8, zipSync } from "fflate";
import { JSDOM } from "jsdom";
import { readMainWordDocument, wordDocumentContainsReviewTitle } from "./word-export-review-title.ts";

const dom = new JSDOM("");
after(() => dom.window.close());
const name = "WordProof-2a0e50be60f54b58aacd4d53e531c24e";
const namespace = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
const paragraph = (...runs) => `<wp:p>${runs.map(text => `<wp:r><wp:t>${text}</wp:t></wp:r>`).join("")}</wp:p>`;
const main = body => `<?xml version="1.0" encoding="UTF-8"?><wp:document xmlns:wp="${namespace}"><wp:body>${body}</wp:body></wp:document>`;
const makeDocx = body => zipSync({ "word/document.xml": strToU8(main(body)) });
const contains = bytes => wordDocumentContainsReviewTitle({
  documentXml: readMainWordDocument(bytes), expectedName: name,
}, new dom.window.DOMParser());

test("accepts the exact fixture name in one Word paragraph, including a split title or demo suffix", () => {
  assert.equal(contains(makeDocx(paragraph(name))), true);
  assert.equal(contains(makeDocx(paragraph("WordProof-", name.slice("WordProof-".length), " (DEMO)"))), true);
});

test("rejects a nonempty Word document from the wrong review and a partial title match", () => {
  assert.equal(contains(makeDocx(paragraph("WordProof-other-review"))), false);
  assert.equal(contains(makeDocx(paragraph(`${name}-other`))), false);
});

test("rejects the marker in a header, XML comment, or different paragraphs", () => {
  const zip = zipSync({
    "word/document.xml": strToU8(main(paragraph("Unrelated review"))),
    "word/header1.xml": strToU8(main(paragraph(name))),
  });
  assert.equal(contains(zip), false);
  assert.equal(contains(makeDocx(`<!--${name}-->${paragraph("Unrelated review")}`)), false);
  assert.equal(contains(makeDocx(paragraph("WordProof-") + paragraph(name.slice("WordProof-".length)))), false);
});

test("fails closed for an absent or malformed main document", () => {
  assert.throws(() => contains(zipSync({ "word/header1.xml": strToU8(main(paragraph(name))) })), /no main document/);
  assert.equal(contains(zipSync({ "word/document.xml": strToU8(`<broken>${name}`) })), false);
});
