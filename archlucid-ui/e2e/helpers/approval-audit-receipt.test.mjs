import assert from "node:assert/strict";
import test from "node:test";

import {
  APPROVAL_AUDIT_EVENT,
  REJECTION_AUDIT_EVENT,
  approvalAuditReceipts,
  rejectionAuditReceipts,
} from "./approval-audit-receipt.ts";

const payload = {
  approvalRequestId: "approval-a",
  runId: "A0000000-0000-4000-8000-000000000001",
  manifestVersion: "manifest-1",
  reviewedByActorKey: "reviewer-id",
  reviewComment: "e2e marker",
  unrelated: "do not project this field",
};
const row = {
  eventType: APPROVAL_AUDIT_EVENT,
  runId: payload.runId.replaceAll("-", ""),
  actorUserId: "reviewer-id",
  actorUserName: "Reviewer",
  correlationId: "correlation",
  dataJson: JSON.stringify(payload),
};

test("selects only the durable approval event with the exact request ID", () => {
  const events = [
    { ...row, eventType: "GovernanceApprovalSubmitted" },
    { ...row, dataJson: JSON.stringify({ ...payload, approvalRequestId: "approval-a-other" }) },
    { ...row, dataJson: "{ invalid json" },
    { ...row, dataJson: "null" },
    row,
  ];
  assert.deepEqual(approvalAuditReceipts(events, "approval-a"), [{
    runId: payload.runId.toLowerCase(),
    payloadRunId: payload.runId.toLowerCase(),
    manifestVersion: "manifest-1",
    actorId: "reviewer-id",
    actorName: "Reviewer",
    payloadActorId: "reviewer-id",
    reviewComment: "e2e marker",
    hasCorrelation: true,
  }]);
});

test("does not hide duplicate approvals or approvals recorded for the wrong actor or review", () => {
  const result = approvalAuditReceipts([row, { ...row, actorUserId: "submitter", runId: "wrong-run" }], "approval-a");
  assert.equal(result.length, 2);
  assert.equal(result[1].actorId, "submitter");
  assert.equal(result[1].runId, "wrong-run");
  assert.equal(result[1].payloadActorId, "reviewer-id");
});

test("selects only the durable rejection event with the exact request ID", () => {
  const rejectionRow = { ...row, eventType: REJECTION_AUDIT_EVENT };
  const events = [
    { ...rejectionRow, dataJson: JSON.stringify({ ...payload, approvalRequestId: "approval-a-other" }) },
    rejectionRow,
  ];
  assert.deepEqual(rejectionAuditReceipts(events, "approval-a"), [{
    runId: payload.runId.toLowerCase(),
    payloadRunId: payload.runId.toLowerCase(),
    manifestVersion: "manifest-1",
    actorId: "reviewer-id",
    actorName: "Reviewer",
    payloadActorId: "reviewer-id",
    reviewComment: "e2e marker",
    hasCorrelation: true,
  }]);
});
