export const APPROVAL_AUDIT_EVENT = "GovernanceApprovalApproved";

export const REJECTION_AUDIT_EVENT = "GovernanceApprovalRejected";

export type ApprovalAuditRow = {
  eventType?: string;
  runId?: string | null;
  actorUserId?: string;
  actorUserName?: string;
  correlationId?: string | null;
  dataJson?: string | null;
};

/** Reviews have both compact and hyphenated GUID spellings at API boundaries. */
export function normalizeApprovalAuditRunId(value: string | null | undefined): string {
  const id = value?.trim().toLowerCase() ?? "";
  return /^[0-9a-f]{32}$/.test(id)
    ? [id.slice(0, 8), id.slice(8, 12), id.slice(12, 16), id.slice(16, 20), id.slice(20)].join("-")
    : id;
}

function governanceReviewAuditReceipts(
  rows: readonly ApprovalAuditRow[],
  approvalRequestId: string,
  eventType: string,
) {
  return rows.flatMap((row) => {
    if (row.eventType !== eventType || typeof row.dataJson !== "string") {
      return [];
    }

    let data: unknown;
    try {
      data = JSON.parse(row.dataJson) as unknown;
    } catch {
      return [];
    }
    if (!data || typeof data !== "object" || !("approvalRequestId" in data)
      || data.approvalRequestId !== approvalRequestId) {
      return [];
    }

    const fields = data as Record<string, unknown>;
    return [{
      runId: normalizeApprovalAuditRunId(row.runId),
      payloadRunId: normalizeApprovalAuditRunId(typeof fields.runId === "string" ? fields.runId : undefined),
      manifestVersion: fields.manifestVersion,
      actorId: row.actorUserId,
      actorName: row.actorUserName,
      payloadActorId: fields.reviewedByActorKey,
      reviewComment: fields.reviewComment,
      hasCorrelation: Boolean(row.correlationId?.trim()),
    }];
  });
}

/** Keep every approval event for this request, even if it has the wrong actor or review. */
export function approvalAuditReceipts(rows: readonly ApprovalAuditRow[], approvalRequestId: string) {
  return governanceReviewAuditReceipts(rows, approvalRequestId, APPROVAL_AUDIT_EVENT);
}

/** Keep every rejection event for this request, even if it has the wrong actor or review. */
export function rejectionAuditReceipts(rows: readonly ApprovalAuditRow[], approvalRequestId: string) {
  return governanceReviewAuditReceipts(rows, approvalRequestId, REJECTION_AUDIT_EVENT);
}
