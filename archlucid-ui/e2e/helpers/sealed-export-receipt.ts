import { createHash } from "node:crypto";
import { unzipSync } from "fflate";

export type SealedExportIdentity = { runId: string; manifestId: string; manifestHash: string };

function normalized(value: unknown): string {
  return typeof value === "string" ? value.trim().toLowerCase() : "";
}

export function assertSealedExportIdentity(bytes: Uint8Array, expected: SealedExportIdentity): void {
  const archivePaths = new Set<string>();
  const contents = unzipSync(bytes, {
    // unzipSync returns a map, so check before equal names can collapse into one entry.
    filter: ({ name }) => {
      const key = name.toLowerCase();
      if (archivePaths.has(key)) throw new Error("Review ZIP contains duplicate file paths.");
      archivePaths.add(key);
      return true;
    },
  });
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
  if (index.schemaVersion !== 1 || !Array.isArray(index.files)) {
    throw new Error("Review ZIP has an unsupported checksum index.");
  }

  const checked = new Set<string>();
  for (const entry of index.files as { path?: unknown; sha256?: unknown; bytes?: unknown }[]) {
    const path = entry?.path;
    const checksum = normalized(entry?.sha256);
    if (typeof path !== "string" || !path || path === "export-manifest.json" || checked.has(path)
      || !/^[a-f\d]{64}$/.test(checksum) || typeof entry.bytes !== "number"
      || !Number.isSafeInteger(entry.bytes) || entry.bytes < 0) {
      throw new Error("Review ZIP contains an invalid or duplicate checksum entry.");
    }
    if (!Object.hasOwn(contents, path)) throw new Error("Review ZIP is missing an indexed file.");
    const content = contents[path]!;
    if (content.length !== entry.bytes || createHash("sha256").update(content).digest("hex") !== checksum) {
      throw new Error("A downloaded file does not match its checksum or byte count.");
    }
    checked.add(path);
  }
  if (!checked.has("manifest.json") || checked.size !== archivePaths.size - 1) {
    throw new Error("Review ZIP contains files missing from its checksum index.");
  }
}
