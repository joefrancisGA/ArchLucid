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

function makeZip(identity, { index = {}, changeBytes = false } = {}) {
  const manifest = Buffer.from(JSON.stringify(identity));
  const sha256 = createHash("sha256").update(manifest).digest("hex").toUpperCase();
  return zipSync({
    "manifest.json": changeBytes ? Buffer.concat([manifest, Buffer.from(" ")]) : manifest,
    "export-manifest.json": Buffer.from(JSON.stringify({
      ...identity, committedManifestHash: identity.manifestHash.toUpperCase(),
      files: [{ path: "manifest.json", sha256 }], ...index,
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
  assert.throws(() => assertSealedExportIdentity(makeZip(approved, { changeBytes: true }), approved), /checksum/);
  const archive = makeZip(approved, { index: { committedManifestHash: control.manifestHash } });
  assert.throws(() => assertSealedExportIdentity(archive, approved), /sealed manifest hash/);
});
