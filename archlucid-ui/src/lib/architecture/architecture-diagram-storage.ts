import type {
  ArchitectureDiagramCacheRecord,
  ArchitectureDiagramEdge,
  ArchitectureDiagramNode,
  ArchitectureDiagramVersion,
  ArchitectureDiagramVersionSource,
} from "@/lib/architecture/architecture-diagram-types";

const STORAGE_PREFIX = "archlucid_architecture_diagram_v1_";

function storageKey(runId: string): string {
  return `${STORAGE_PREFIX}${runId.trim()}`;
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

function isStoredVersion(value: unknown): boolean {
  if (!isObject(value)) {
    return false;
  }

  return (
    typeof value.versionId === "string" &&
    typeof value.savedAtUtc === "string" &&
    (value.source === "generated" || value.source === "user-edit" || value.source === "regenerated") &&
    typeof value.mermaidSource === "string" &&
    typeof value.contentFingerprint === "string" &&
    typeof value.label === "string"
  );
}

function isStoredOverride(value: unknown): boolean {
  return isObject(value) && typeof value.id === "string";
}

function isArchitectureDiagramCacheRecord(value: unknown): value is ArchitectureDiagramCacheRecord {
  if (!isObject(value)) {
    return false;
  }

  return (
    typeof value.runId === "string" &&
    typeof value.contentFingerprint === "string" &&
    typeof value.activeVersionId === "string" &&
    Array.isArray(value.versions) &&
    value.versions.every(isStoredVersion) &&
    Array.isArray(value.nodeOverrides) &&
    value.nodeOverrides.every(isStoredOverride) &&
    Array.isArray(value.edgeOverrides) &&
    value.edgeOverrides.every(isStoredOverride)
  );
}

function tryPersistArchitectureDiagramCache(record: ArchitectureDiagramCacheRecord): boolean {
  record = normalizeArchitectureDiagramCacheRecord(record);
  if (typeof window === "undefined") {
    return true;
  }

  try {
    window.localStorage.setItem(storageKey(record.runId), JSON.stringify(record));

    return true;
  } catch {
    return false;
  }
}

function normalizeArchitectureDiagramRunId(runId: string): string {
  return runId.trim();
}



function normalizeArchitectureDiagramContentFingerprint(contentFingerprint: string): string {
  return contentFingerprint.trim();
}


function normalizeArchitectureDiagramCacheRecord(
  record: ArchitectureDiagramCacheRecord,
): ArchitectureDiagramCacheRecord {
  const normalizedRunId = normalizeArchitectureDiagramRunId(record.runId);
  const normalizedContentFingerprint = normalizeArchitectureDiagramContentFingerprint(
    record.contentFingerprint,
  );
  const versions = record.versions.map((version) => {
    const normalizedVersionFingerprint = normalizeArchitectureDiagramContentFingerprint(
      version.contentFingerprint,
    );

    if (normalizedVersionFingerprint === version.contentFingerprint) {
      return version;
    }

    return {
      ...version,
      contentFingerprint: normalizedVersionFingerprint,
    };
  });

  if (
    normalizedRunId === record.runId &&
    normalizedContentFingerprint === record.contentFingerprint &&
    versions === record.versions
  ) {
    return record;
  }

  return {
    ...record,
    runId: normalizedRunId,
    contentFingerprint: normalizedContentFingerprint,
    versions,
  };
}

function createVersionId(): string {
  if (typeof crypto !== "undefined" && typeof crypto.randomUUID === "function") {
    return crypto.randomUUID();
  }

  return `diagram_${Date.now()}`;
}

export function readArchitectureDiagramCache(runId: string): ArchitectureDiagramCacheRecord | null {
  if (typeof window === "undefined") {
    return null;
  }

  const trimmedRunId = runId.trim();

  if (trimmedRunId.length === 0) {
    return null;
  }

  try {
    const raw = window.localStorage.getItem(storageKey(trimmedRunId));

    if (raw === null || raw.length === 0) {
      return null;
    }

    const parsed: unknown = JSON.parse(raw);

    if (!isArchitectureDiagramCacheRecord(parsed) || parsed.runId.trim() !== trimmedRunId) {
      return null;
    }

    return normalizeArchitectureDiagramCacheRecord(parsed);
  } catch {
    return null;
  }
}

export function writeArchitectureDiagramCache(record: ArchitectureDiagramCacheRecord): void {
  if (typeof window === "undefined") {
    return;
  }

  tryPersistArchitectureDiagramCache(record);
}

export function getActiveArchitectureDiagramVersion(
  cache: ArchitectureDiagramCacheRecord | null,
): ArchitectureDiagramVersion | null {
  if (cache === null) {
    return null;
  }

  return cache.versions.find((version) => version.versionId === cache.activeVersionId) ?? null;
}

export function shouldRegenerateArchitectureDiagram(
  cache: ArchitectureDiagramCacheRecord | null,
  contentFingerprint: string,
  forceRegenerate: boolean,
): boolean {
  if (forceRegenerate) {
    return true;
  }

  if (cache === null) {
    return true;
  }

  return (
    normalizeArchitectureDiagramContentFingerprint(cache.contentFingerprint) !==
    normalizeArchitectureDiagramContentFingerprint(contentFingerprint)
  );
}

export type ArchitectureDiagramAppendResult = {
  readonly record: ArchitectureDiagramCacheRecord;
  readonly writeFailed: boolean;
};

export function appendArchitectureDiagramVersion(input: {
  readonly runId: string;
  readonly contentFingerprint: string;
  readonly mermaidSource: string;
  readonly source: ArchitectureDiagramVersionSource;
  readonly label: string;
  readonly nodeOverrides?: readonly ArchitectureDiagramNode[];
  readonly edgeOverrides?: readonly ArchitectureDiagramEdge[];
}): ArchitectureDiagramAppendResult {
  const normalizedRunId = normalizeArchitectureDiagramRunId(input.runId);
  const normalizedContentFingerprint = normalizeArchitectureDiagramContentFingerprint(input.contentFingerprint);
  const existing = readArchitectureDiagramCache(normalizedRunId);
  const versionId = createVersionId();
  const version: ArchitectureDiagramVersion = {
    versionId,
    savedAtUtc: new Date().toISOString(),
    source: input.source,
    mermaidSource: input.mermaidSource,
    contentFingerprint: normalizedContentFingerprint,
    label: input.label,
  };
  const versions = [...(existing?.versions ?? []), version].slice(-20);
  const record: ArchitectureDiagramCacheRecord = {
    runId: normalizedRunId,
    contentFingerprint: normalizedContentFingerprint,
    activeVersionId: versionId,
    versions,
    nodeOverrides: input.nodeOverrides ?? existing?.nodeOverrides ?? [],
    edgeOverrides: input.edgeOverrides ?? existing?.edgeOverrides ?? [],
  };

  let writeFailed = false;

  if (typeof window !== "undefined") {
    writeFailed = !tryPersistArchitectureDiagramCache(record);
  }

  return { record, writeFailed };
}

export function setArchitectureDiagramNodeOverrides(
  runId: string,
  nodeOverrides: readonly ArchitectureDiagramNode[],
  edgeOverrides: readonly ArchitectureDiagramEdge[],
): ArchitectureDiagramCacheRecord | null {
  const existing = readArchitectureDiagramCache(runId);

  if (existing === null) {
    return null;
  }

  const record: ArchitectureDiagramCacheRecord = {
    ...existing,
    nodeOverrides,
    edgeOverrides,
  };

  writeArchitectureDiagramCache(record);

  return record;
}

export function activateArchitectureDiagramVersion(
  runId: string,
  versionId: string,
): ArchitectureDiagramCacheRecord | null {
  const existing = readArchitectureDiagramCache(runId);

  if (existing === null) {
    return null;
  }

  const version = existing.versions.find((entry) => entry.versionId === versionId);

  if (version === undefined) {
    return null;
  }

  const record: ArchitectureDiagramCacheRecord = {
    ...existing,
    activeVersionId: versionId,
    contentFingerprint: normalizeArchitectureDiagramContentFingerprint(version.contentFingerprint),
  };

  writeArchitectureDiagramCache(record);

  return record;
}
