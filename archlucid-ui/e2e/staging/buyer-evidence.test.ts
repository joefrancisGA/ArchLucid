import { createHash } from "node:crypto";
import { strToU8, zipSync } from "fflate";
import { expect, test } from "vitest";

import { checkBuyerEvidence, explicitStagingOrigin } from "./buyer-evidence";

const runId = "11111111-1111-1111-1111-111111111111";
const manifestId = "22222222-2222-2222-2222-222222222222";
const foreign = "33333333-3333-3333-3333-333333333333";
const summary = { run: { runId, goldenManifestId: manifestId } };

function exported(options: { manifestId?: string; manifestRun?: string; payloadManifestId?: string; hash?: string; omit?: boolean } = {}) {
  const payload = strToU8(JSON.stringify({ runId: options.manifestRun ?? runId, manifestId: options.payloadManifestId ?? manifestId }));
  const metadata = strToU8(JSON.stringify({
    schemaVersion: 1, runId, manifestId: options.manifestId ?? manifestId,
    files: [{
      path: "manifest.json", bytes: payload.length,
      sha256: options.hash ?? createHash("sha256").update(payload).digest("hex").toUpperCase(),
    }],
  }));

  return zipSync({ "export-manifest.json": metadata, ...(options.omit ? {} : { "manifest.json": payload }) });
}

test("accepts a matching buyer summary and exact downloaded manifest", () => {
  expect(() => checkBuyerEvidence(`run:${runId}`, summary, exported({ manifestRun: runId.replace(/-/g, "") }))).not.toThrow();
});

test.each([
  [exported({ manifestId: foreign }), /same sealed review/],
  [exported({ manifestRun: foreign }), /different review/],
  [exported({ payloadManifestId: foreign }), /different review/],
  [exported({ hash: "0".repeat(64) }), /does not match/],
  [exported({ omit: true }), /missing a required/],
])("rejects mismatched or missing downloaded evidence %#", (archive, reason) => {
  expect(() => checkBuyerEvidence(runId, summary, archive)).toThrow(reason);
});

test("requires explicit HTTPS origins and rejects credential-shaped URLs", () => {
  expect(explicitStagingOrigin("https://stage.example/")).toBe("https://stage.example");
  for (const value of [undefined, "http://stage.example", "https://user@stage.example", "https://stage.example/path"]) {
    expect(() => explicitStagingOrigin(value)).toThrow();
  }
});
