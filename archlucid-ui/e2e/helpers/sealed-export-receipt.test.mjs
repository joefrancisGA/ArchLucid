import assert from "node:assert/strict";
import { createHash } from "node:crypto";
import test from "node:test";
import { zipSync } from "fflate";
import { assertSealedExportIdentity } from "./sealed-export-receipt.ts";

const approved = {
  runId: "a0000000-0000-4000-8000-000000000001",
  manifestId: "a0000000-0000-4000-8000-000000000002",
  manifestHash: "a".repeat(64),
};
const control = {
  runId: "b0000000-0000-4000-8000-000000000001",
  manifestId: "b0000000-0000-4000-8000-000000000002",
  manifestHash: "b".repeat(64),
};

function makeZip(identity, { index = {}, rewrite = (files) => files } = {}) {
  const files = {
    "manifest.json": Buffer.from(JSON.stringify(identity)),
    "README.txt": Buffer.from("Review evidence"),
    "artifacts/architecture-graph.png": Buffer.from([0, 127, 255]),
    "artifacts/empty.txt": Buffer.alloc(0),
  };
  const entries = Object.entries(files).map(([path, content]) => ({
    path, bytes: content.length, sha256: createHash("sha256").update(content).digest("hex").toUpperCase(),
  }));
  return zipSync({
    ...rewrite(files),
    "export-manifest.json": Buffer.from(JSON.stringify({
      schemaVersion: 1, ...identity, committedManifestHash: identity.manifestHash.toUpperCase(),
      files: entries, ...index,
    })),
  });
}

test("accepts the exact approved seal and checksum, independent of hash casing", () => {
  assert.doesNotThrow(() => assertSealedExportIdentity(makeZip(approved), approved));
});
test("rejects a valid archive of another sealed review", () => {
  assert.throws(() => assertSealedExportIdentity(makeZip(control), approved), /different sealed review/);
});
test("rejects an index retargeted to a different manifest", () => {
  const archive = makeZip(approved, { index: { manifestId: control.manifestId } });
  assert.throws(() => assertSealedExportIdentity(archive, approved), /different sealed review/);
});
test("rejects altered manifest bytes and a replaced seal hash", () => {
  assert.throws(() => assertSealedExportIdentity(makeZip(approved, { rewrite: (files) => ({ ...files, "manifest.json": Buffer.concat([files["manifest.json"], Buffer.from(" ")]) }) }), approved), /checksum/);
  const archive = makeZip(approved, { index: { committedManifestHash: control.manifestHash } });
  assert.throws(() => assertSealedExportIdentity(archive, approved), /sealed manifest hash/);
});


test("rejects same-length changes to a non-manifest artifact with the original index", () => {
  const archive = makeZip(approved, {
    rewrite: (files) => ({ ...files, "artifacts/architecture-graph.png": Buffer.from([0, 128, 255]) }),
  });
  assert.throws(() => assertSealedExportIdentity(archive, approved), /checksum/);
});

test("rejects a removed or unindexed file", () => {
  const missing = makeZip(approved, { rewrite: ({ "README.txt": _readme, ...files }) => files });
  assert.throws(() => assertSealedExportIdentity(missing, approved), /missing an indexed file/);
  const extra = makeZip(approved, { rewrite: (files) => ({ ...files, "unlisted.txt": Buffer.alloc(0) }) });
  assert.throws(() => assertSealedExportIdentity(extra, approved), /missing from its checksum index/);
});

test("rejects ambiguous ZIP paths, duplicate index records, and an incorrect indexed byte count", () => {
  const ambiguous = makeZip(approved, { rewrite: (files) => ({ ...files, "readme.txt": files["README.txt"] }) });
  assert.throws(() => assertSealedExportIdentity(ambiguous, approved), /duplicate file paths/);
  const data = Buffer.from(JSON.stringify(approved));
  const row = { path: "manifest.json", bytes: data.length, sha256: createHash("sha256").update(data).digest("hex") };
  const duplicate = makeZip(approved, { index: { files: [row, row] } });
  assert.throws(() => assertSealedExportIdentity(duplicate, approved), /duplicate checksum entry/);
  const wrongCount = makeZip(approved, { index: { files: [{ ...row, bytes: row.bytes + 1 }] } });
  assert.throws(() => assertSealedExportIdentity(wrongCount, approved), /byte count/);
});
