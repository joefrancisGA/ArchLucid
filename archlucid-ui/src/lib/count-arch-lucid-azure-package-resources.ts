import { strFromU8, unzipSync } from "fflate";

import { AZURE_EXTRACTOR_PACKAGE_RESOURCES_ENTRY } from "@/lib/read-arch-lucid-azure-package-zip";
import { findZipEntryName } from "@/lib/zip-entry-names";

export function countArchLucidAzurePackageResourcesFromBytes(bytes: Uint8Array): number | null {
  try {
    const entries = unzipSync(bytes);
    const resourcesEntry = findZipEntryName(entries, AZURE_EXTRACTOR_PACKAGE_RESOURCES_ENTRY);

    if (resourcesEntry === null) {
      return null;
    }

    const raw = entries[resourcesEntry];

    if (raw === undefined || raw.length === 0) {
      return null;
    }

    const parsed = JSON.parse(strFromU8(raw, false)) as unknown;

    if (!Array.isArray(parsed)) {
      return null;
    }

    return parsed.length;
  } catch {
    return null;
  }
}

/** Best-effort receipt metadata. A failed local read must not hide a server-accepted upload. */
export async function countArchLucidAzurePackageResourcesFromFile(file: File): Promise<number | null> {
  let buffer: ArrayBuffer;

  try {
    buffer = await file.arrayBuffer();
  } catch {
    return null;
  }

  return countArchLucidAzurePackageResourcesFromBytes(new Uint8Array(buffer));
}
