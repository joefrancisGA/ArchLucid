import { reviewReadinessFromDraftDocument } from "@/lib/architecture/architecture-draft-readiness";
import type { ArchitectureDraftCustomerStatus } from "@/lib/architecture/architecture-draft-status";
import {
  ARCHITECTURE_DRAFT_OWNER_NOT_STORED_LABEL,
  architectureDraftDisplayName,
  customerFacingArchitectureDraftTitle,
  resolveArchitectureDraftCustomerStatus,
} from "@/lib/architecture/architecture-draft-status";
import { architectureDraftSpawnedRunId, architectureDraftHasLinkedReview } from "@/lib/architecture/architecture-draft-handoff-gate";
import {
  ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT,
  readOperatorScopeFromStorage,
} from "@/lib/operator/operator-scope-storage";
import type { DraftRequestResponse, DraftRequestStatus } from "@/types/draft-intake";

const STORAGE_KEY_PREFIX = "archlucid_architecture_draft_registry_v1:";
const LEGACY_STORAGE_KEY = "archlucid_architecture_draft_registry_v1";

function architectureDraftRegistryStorageKey(): string {
  const scope = readOperatorScopeFromStorage();

  if (scope === null) {
    return `${STORAGE_KEY_PREFIX}unscoped`;
  }

  return `${STORAGE_KEY_PREFIX}${scope.tenantId}:${scope.workspaceId}:${scope.projectId}`;
}

export type ArchitectureDraftRegistryEntry = {
  readonly draftId: string;
  readonly displayName: string;
  readonly customerStatus: ArchitectureDraftCustomerStatus;
  readonly ownerLabel: string;
  readonly lastUpdatedUtc: string;
  readonly linkedReviewId: string | null;
  readonly serverUpdatedUtc: string;
  /** Durable architecture identity when ensure-on-create has run (ADR 0074 / AO-08). */
  readonly parentArchitectureId?: string | null;
  /** Server lifecycle from the last registry upsert — drives home resume vs review routing. */
  readonly serverDraftStatus?: DraftRequestStatus;
  /** Creator identity from the architecture draft API when known. */
  readonly createdByUserId?: string | null;
};

type ArchitectureDraftRegistrySnapshot = {
  readonly entries: ArchitectureDraftRegistryEntry[];
};

function readSnapshot(): ArchitectureDraftRegistrySnapshot {
  if (typeof window === "undefined") {
    return { entries: [] };
  }

  try {
    const storageKey = architectureDraftRegistryStorageKey();
    let raw = window.localStorage.getItem(storageKey);

    if (raw === null && storageKey.endsWith(":unscoped")) {
      raw = window.localStorage.getItem(LEGACY_STORAGE_KEY);
    }

    if (raw === null || raw.trim().length === 0) {
      return { entries: [] };
    }

    const parsed: unknown = JSON.parse(raw);

    if (
      typeof parsed !== "object" ||
      parsed === null ||
      !Array.isArray((parsed as ArchitectureDraftRegistrySnapshot).entries)
    ) {
      return { entries: [] };
    }

    const snapshot = parsed as ArchitectureDraftRegistrySnapshot;

    return {
      entries: snapshot.entries.map((entry) => ({
        ...entry,
        draftId:
          typeof (entry as { draftId?: string }).draftId === "string"
            ? (entry as { draftId: string }).draftId
            : (entry as { architectureId?: string }).architectureId ?? "",
      })),
    };
  } catch {
    return { entries: [] };
  }
}

function writeSnapshot(snapshot: ArchitectureDraftRegistrySnapshot): void {
  if (typeof window === "undefined") {
    return;
  }

  window.localStorage.setItem(architectureDraftRegistryStorageKey(), JSON.stringify(snapshot));
  // Null marks the snapshot cache stale. Do not use "" — that is also the signature for an empty list.
  cachedArchitectureDraftRegistrySignature = null;
  notifyArchitectureDraftRegistryListeners();
}

const architectureDraftRegistryListeners = new Set<() => void>();

let cachedArchitectureDraftRegistrySnapshot: readonly ArchitectureDraftRegistryEntry[] = [];
let cachedArchitectureDraftRegistrySignature: string | null = null;

function architectureDraftRegistrySignature(entries: readonly ArchitectureDraftRegistryEntry[]): string {
  return entries
    .map(
      (entry) =>
        `${entry.draftId}:${entry.lastUpdatedUtc}:${entry.customerStatus}:${entry.linkedReviewId ?? ""}:${entry.serverDraftStatus ?? ""}:${entry.displayName}:${entry.ownerLabel}`,
    )
    .join("|");
}

function notifyArchitectureDraftRegistryListeners(): void {
  for (const listener of architectureDraftRegistryListeners) {
    listener();
  }
}

/** `useSyncExternalStore` subscription for browser-local draft registry reads (TB-1450). */
export function subscribeArchitectureDraftRegistry(onStoreChange: () => void): () => void {
  architectureDraftRegistryListeners.add(onStoreChange);

  const onStorage = (event: StorageEvent): void => {
    if (event.key !== null && event.key.startsWith(STORAGE_KEY_PREFIX)) {
      onStoreChange();
    }
  };

  const onScopeChanged = (): void => {
    cachedArchitectureDraftRegistrySignature = null;
    onStoreChange();
  };

  if (typeof window !== "undefined") {
    window.addEventListener("storage", onStorage);
    window.addEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, onScopeChanged);
  }

  return () => {
    architectureDraftRegistryListeners.delete(onStoreChange);

    if (typeof window !== "undefined") {
      window.removeEventListener("storage", onStorage);
      window.removeEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, onScopeChanged);
    }
  };
}

/** Stable snapshot for `useSyncExternalStore` — avoids rerender loops when data is unchanged. */
export function getArchitectureDraftRegistrySnapshot(): readonly ArchitectureDraftRegistryEntry[] {
  const next = listArchitectureDraftRegistryEntries();
  const nextSignature = architectureDraftRegistrySignature(next);

  if (nextSignature === cachedArchitectureDraftRegistrySignature) {
    return cachedArchitectureDraftRegistrySnapshot;
  }

  cachedArchitectureDraftRegistrySignature = nextSignature;
  cachedArchitectureDraftRegistrySnapshot = next;

  return cachedArchitectureDraftRegistrySnapshot;
}

/** SSR / hydration fallback for {@link getArchitectureDraftRegistrySnapshot}. */
export function getArchitectureDraftRegistryServerSnapshot(): readonly ArchitectureDraftRegistryEntry[] {
  return [];
}

export function listArchitectureDraftRegistryEntries(): ArchitectureDraftRegistryEntry[] {
  return readSnapshot()
    .entries.slice()
    .sort((left, right) => right.lastUpdatedUtc.localeCompare(left.lastUpdatedUtc))
    .map((entry) => ({
      ...entry,
      displayName: customerFacingArchitectureDraftTitle(entry.displayName, entry.lastUpdatedUtc),
    }));
}

export function upsertArchitectureDraftRegistryEntry(
  entry: ArchitectureDraftRegistryEntry,
): ArchitectureDraftRegistryEntry {
  const snapshot = readSnapshot();
  const nextEntries = snapshot.entries.filter((row) => row.draftId !== entry.draftId);
  nextEntries.unshift(entry);
  writeSnapshot({ entries: nextEntries });

  return entry;
}

export function removeArchitectureDraftRegistryEntry(draftId: string): void {
  const snapshot = readSnapshot();
  writeSnapshot({
    entries: snapshot.entries.filter((row) => row.draftId !== draftId),
  });
}

function deriveRegistryCustomerStatus(
  draft: DraftRequestResponse,
  options: {
    readonly customerStatus?: ArchitectureDraftCustomerStatus;
    readonly linkedReviewId?: string | null;
  },
): ArchitectureDraftCustomerStatus {
  const linkedReviewId = options.linkedReviewId ?? architectureDraftSpawnedRunId(draft);
  const reviewReadinessValid = reviewReadinessFromDraftDocument(draft).isValid;
  const fieldBasedStatus = resolveArchitectureDraftCustomerStatus({
    linkedReviewId,
    reviewReadinessValid,
    registryStatus: options.customerStatus,
  });

  if (
    fieldBasedStatus === "review-linked" ||
    fieldBasedStatus === "archived" ||
    fieldBasedStatus === "ready-for-review"
  ) {
    return fieldBasedStatus;
  }

  if (draft.status === "Admitted" || draft.status === "Submitted") {
    return "ready-for-review";
  }

  return fieldBasedStatus;
}

export function buildArchitectureDraftRegistryEntry(
  draft: DraftRequestResponse,
  options: {
    readonly customerStatus?: ArchitectureDraftCustomerStatus;
    readonly ownerLabel?: string;
    readonly linkedReviewId?: string | null;
  } = {},
): ArchitectureDraftRegistryEntry {
  const linkedReviewId = options.linkedReviewId ?? architectureDraftSpawnedRunId(draft);

  const parentArchitectureId = draft.architectureId?.trim() ?? "";

  return {
    draftId: draft.draftId,
    displayName: architectureDraftDisplayName(draft.document.systemName, draft.document.freeTextIntent),
    customerStatus: deriveRegistryCustomerStatus(draft, options),
    ownerLabel: options.ownerLabel ?? ARCHITECTURE_DRAFT_OWNER_NOT_STORED_LABEL,
    lastUpdatedUtc: draft.updatedUtc,
    linkedReviewId,
    parentArchitectureId: parentArchitectureId.length > 0 ? parentArchitectureId : null,
    serverUpdatedUtc: draft.updatedUtc,
    serverDraftStatus: draft.status,
    createdByUserId: draft.createdByUserId ?? null,
  };
}

/** Drafts that still belong on home as unfinished architecture work (not archived, no spawned review). */
export function countUnlinkedArchitectureDraftRegistryEntries(
  entries: readonly ArchitectureDraftRegistryEntry[],
): number {
  return entries.filter(
    (entry) => entry.customerStatus !== "archived" && !architectureDraftHasLinkedReview(entry),
  ).length;
}
