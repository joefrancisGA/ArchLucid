import { createHash } from "node:crypto";
import { unzipSync } from "fflate";

export type SealedExportIdentity = { runId: string; manifestId: string; manifestHash: string };

function normalized(value: unknown): string {
  return typeof value === "string" ? value.trim().toLowerCase() : "";
}

export function assertSealedExportIdentity(bytes: Uint8Array, expected: SealedExportIdentity): void {
  const contents = unzipSync(bytes);
  const manifestBytes = contents["manifest.json"];
  const indexBytes = contents["export-manifest.json"];
  if (!manifestBytes || !indexBytes) throw new Error("Review ZIP lacks its manifest or checksum index.");
  const decode = new TextDecoder("utf-8", { fatal: true });
  const manifest = JSON.parse(decode.decode(manifestBytes)) as Record<string, unknown>;
  const index = JSON.parse(decode.decode(indexBytes)) as Record<string, unknown>;
  const matches = (value: Record<string, unknown>) =>
    normalized(value.runId) === normalized(expected.runId)
    && normalized(value.manifestId) === normalized(expected.manifestId);
  if (!matches(manifest) || !matches(index)) throw new Error("Review ZIP belongs to a different sealed review.");
  if (!/^[a-f\d]{64}$/.test(normalized(expected.manifestHash))
    || normalized(manifest.manifestHash) !== normalized(expected.manifestHash)
    || normalized(index.committedManifestHash) !== normalized(expected.manifestHash)) {
    throw new Error("Review ZIP does not carry the approved sealed manifest hash.");
  }
  const entries = index.files as { path?: string; sha256?: string }[] | undefined;
  const checksums = Array.isArray(entries) ? entries.filter((entry) => entry.path === "manifest.json") : [];
  if (checksums.length !== 1
    || normalized(checksums[0]?.sha256) !== createHash("sha256").update(manifestBytes).digest("hex")) {
    throw new Error("The downloaded manifest bytes do not match their checksum.");
  }
}
