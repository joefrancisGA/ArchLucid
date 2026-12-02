import { createHash } from "node:crypto";
import { strFromU8, unzipSync } from "fflate";

const identifier = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
const archiveLimit = 16 * 1024 * 1024;

export function explicitStagingOrigin(value: string | undefined): string {
  if (!value) throw new Error("An explicit staging origin is required.");
  const url = new URL(value);
  if (url.protocol !== "https:" || url.username || url.password || url.search || url.hash || url.pathname !== "/") {
    throw new Error("A staging origin must be HTTPS with no credentials, query, or path.");
  }

  return url.origin;
}

function runGuid(value: unknown): string {
  if (typeof value !== "string") throw new Error("Missing review identity.");
  const id = value.replace(/^run:/i, "");
  if (!identifier.test(id) && !/^[0-9a-f]{32}$/i.test(id)) throw new Error("Invalid review identity.");

  return id.replace(/-/g, "").toLowerCase();
}

export function checkBuyerEvidence(runId: string, summary: unknown, zip: Uint8Array): void {
  const expectedRun = runGuid(runId);
  const buyer = summary as { run?: { runId?: string; goldenManifestId?: string } } | null;
  if (runGuid(buyer?.run?.runId) !== expectedRun) throw new Error("Buyer summary refers to a different review.");
  const expectedManifest = runGuid(buyer?.run?.goldenManifestId);

  if (zip.byteLength === 0 || zip.byteLength > archiveLimit) throw new Error("Export is empty or exceeds the smoke budget.");
  const required = new Set(["manifest.json", "export-manifest.json"]);
  const seen = new Set<string>();
  const files = unzipSync(zip, {
    filter: ({ name, originalSize }) => {
      if (!required.has(name)) return false;
      if (originalSize > archiveLimit) throw new Error("Export entry exceeds the smoke budget.");
      if (seen.has(name)) throw new Error("Export contains duplicate manifest entries.");
      seen.add(name);

      return true;
    },
  });
  if (seen.size !== required.size) throw new Error("Export is missing a required manifest entry.");

  const index = JSON.parse(strFromU8(files["export-manifest.json"])) as {
    schemaVersion?: number;
    runId?: string;
    manifestId?: string;
    files?: { path?: string; bytes?: number; sha256?: string }[];
  };
  if (index.schemaVersion !== 1 || runGuid(index.runId) !== expectedRun || runGuid(index.manifestId) !== expectedManifest) {
    throw new Error("Buyer summary and export index do not refer to the same sealed review.");
  }
  const bytes = files["manifest.json"];
  const listed = index.files?.filter((entry) => entry.path === "manifest.json") ?? [];
  if (listed.length !== 1 || listed[0].bytes !== bytes.byteLength
      || listed[0].sha256?.toLowerCase() !== createHash("sha256").update(bytes).digest("hex")) {
    throw new Error("Downloaded manifest does not match the export index.");
  }
  const manifest = JSON.parse(strFromU8(bytes)) as { runId?: string; manifestId?: string };
  if (runGuid(manifest.runId) !== expectedRun || runGuid(manifest.manifestId) !== expectedManifest) {
    throw new Error("Downloaded manifest refers to a different review or manifest.");
  }
}
