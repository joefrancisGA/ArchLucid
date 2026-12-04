import type { QuickDecisionFinding } from "@/lib/quick-decision-finding-from-detail";
import { isDecisionGradeFindingForExport } from "./decision-grade-finding-export-filter";
import { normalizeTemporalConclusionHold } from "./finding-temporal-conclusion-hold";

const PAGE_SIZE = 200;
const MAX_PAGES = 20;
const unavailable = "Could not confirm the scoped findings snapshot for export. Refresh the review and try again.";

function uuidKey(raw: unknown): string | null {
  if (typeof raw !== "string") return null;
  if (!/^(?:[\da-f]{32}|[\da-f]{8}-[\da-f]{4}-[\da-f]{4}-[\da-f]{4}-[\da-f]{12})$/i.test(raw)) return null;
  const compact = raw.replaceAll("-", "").toLowerCase();
  return /^0+$/.test(compact) ? null : compact;
}

function findingKey(raw: string): string {
  return raw.trim().toLowerCase();
}

type MetadataPage = {
  readonly runId?: unknown;
  readonly findingsSnapshotId?: unknown;
  readonly hasMore?: unknown;
  readonly items?: unknown;
  readonly nextCursorSortOrder?: unknown;
  readonly nextCursorFindingRecordId?: unknown;
};

export type ReadFindingExportPage = (query: URLSearchParams, signal: AbortSignal) => Promise<MetadataPage>;

/** At most one request per page of the existing run-scoped list, never an inspection request per finding. */
export async function overlayBulkFindingExportHolds(
  runId: string,
  findings: readonly QuickDecisionFinding[],
  readPage: ReadFindingExportPage,
  signal: AbortSignal,
): Promise<readonly QuickDecisionFinding[]> {
  const wanted = new Set(findings.filter(isDecisionGradeFindingForExport).map(f => findingKey(f.findingId)));
  if (wanted.size === 0) return findings;

  const expectedRun = uuidKey(runId);
  if (expectedRun === null) throw new Error(unavailable);
  let snapshot: string | null = null;
  let cursor: { order: number; id: string } | null = null;
  const visited = new Set<string>();
  const holds = new Map<string, string | null>();

  for (let index = 0; index < MAX_PAGES; index += 1) {
    signal.throwIfAborted();
    const query = new URLSearchParams({ orderBy: "sortOrder", take: String(PAGE_SIZE) });
    if (cursor !== null) {
      query.set("cursorSortOrder", String(cursor.order));
      query.set("cursorFindingRecordId", cursor.id);
    }
    const page = await readPage(query, signal);
    signal.throwIfAborted();
    const observedSnapshot = uuidKey(page.findingsSnapshotId);
    if (uuidKey(page.runId) !== expectedRun || observedSnapshot === null ||
        (snapshot !== null && snapshot !== observedSnapshot) ||
        typeof page.hasMore !== "boolean" || !Array.isArray(page.items) || page.items.length > PAGE_SIZE) {
      throw new Error(unavailable);
    }
    snapshot = observedSnapshot;
    for (const row of page.items) {
      if (row === null || typeof row !== "object" || typeof row.findingId !== "string" ||
          !Object.hasOwn(row, "temporalConclusionHold")) {
        throw new Error(unavailable);
      }
      const id = findingKey(row.findingId);
      if (!wanted.has(id)) continue;
      const hold = normalizeTemporalConclusionHold(row.temporalConclusionHold);
      if (!holds.has(id) || hold === "incompatible" || (hold !== null && holds.get(id) === null)) holds.set(id, hold);
    }
    // Complete the snapshot scan so a later duplicate cannot restore eligibility.
    if (!page.hasMore) {
      return findings.map(finding => {
        if (!isDecisionGradeFindingForExport(finding)) return finding;
        const id = findingKey(finding.findingId);
        const hold = holds.has(id) ? holds.get(id) ?? null : "unknown";
        return { ...finding, temporalConclusionHold: finding.temporalConclusionHold ?? hold };
      });
    }
    const order = page.nextCursorSortOrder;
    const id = page.nextCursorFindingRecordId;
    if (typeof order !== "number" || !Number.isSafeInteger(order) || typeof id !== "string" || uuidKey(id) === null ||
        page.items.length === 0) throw new Error(unavailable);
    const token = `${order}:${uuidKey(id)}`;
    if (visited.has(token)) throw new Error(unavailable);
    visited.add(token);
    cursor = { order, id };
  }
  throw new Error("The findings export exceeds the scoped page limit. Use the server-generated review CSV instead.");
}
