"use client";

import { EnterpriseCompactEmptyState } from "@/components/EnterpriseCompactEmptyState";
import { InfraEvidenceSnapshotCapturedTime } from "@/components/infra-evidence/InfraEvidenceSnapshotCapturedTime";
import { Button } from "@/components/ui/button";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableHeadRow,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { StatusTag } from "@/components/ui/status-tag";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { formatAzureResourceDisplay } from "@/lib/infra-evidence/format-azure-resource-display";
import { infraEvidenceSnapshotCaptureStatusTagProps } from "@/lib/infra-evidence/infra-evidence-snapshot-capture-status";

import type { PublicIpAssessment, PublicIpAssessmentItem } from "./public-ip-assessment-api";
import { publicIpAssessmentJustification } from "./public-ip-assessment-justification";

const PUBLIC_NETWORK_ACCESS = "Recorded public network access disabled";
const INBOUND_DENY = "Recorded inbound deny rule";

function evidenceLabel(kind: string): string {
  switch (kind) {
    case "publicIpInventory": return "Public IP inventory record";
    case "ipAddress": return "IP address";
    case "inventoryPublicIpAttachment": return "Recorded attachment";
    case "attachmentTargetInventory": return "Attachment target inventory record";
    case "publicNetworkAccessDisabled": return PUBLIC_NETWORK_ACCESS;
    case "inboundDenyRulePresent": return INBOUND_DENY;
    default: return "Unrecognized evidence type";
  }
}

function attachmentLabel(item: PublicIpAssessmentItem): string {
  if (item.attachmentStatus === "attached" && item.attachedResourceId !== null) {
    return "Attachment recorded";
  }

  return item.attachmentStatus === "noAttachmentObserved"
    ? "No attachment recorded in this capture"
    : "Attachment unknown";
}

function RecordedControls({ item }: { readonly item: PublicIpAssessmentItem }) {
  const controlKinds = new Set(
    item.evidence.filter((entry) => entry.provenance === "ObservedFact").map((entry) => entry.kind),
  );
  const controls = [
    ...(controlKinds.has("publicNetworkAccessDisabled") ? [PUBLIC_NETWORK_ACCESS] : []),
    ...(controlKinds.has("inboundDenyRulePresent") ? [INBOUND_DENY] : []),
  ];

  if (item.attachmentStatus === "attached" && item.attachedResourceId !== null
      && item.intendedReachability === "restrictiveControlPresent" && controls.length > 0) {
    return <ul className="list-disc space-y-1 pl-4">{controls.map((control) => <li key={control}>{control}</li>)}</ul>;
  }

  if (item.attachmentStatus === "noAttachmentObserved" && item.intendedReachability === "noAttachmentInEvidence") {
    return <>No attachment in evidence to assess for controls</>;
  }

  return <>Insufficient evidence to describe restrictive controls</>;
}

function AssessmentRow({ item, hasCaptureGaps }: {
  readonly item: PublicIpAssessmentItem;
  readonly hasCaptureGaps: boolean;
}) {
  const ipLabel = item.ipAddress ?? "Address unavailable";
  const targetId = item.attachmentStatus === "attached" ? item.attachedResourceId : null;

  return (
    <EnterpriseTableRow>
      <EnterpriseTableCell className="align-top">
        <span className="font-mono">{ipLabel}</span>
        <span className="block break-words text-al-text-secondary">
          {formatAzureResourceDisplay(item.publicIpResourceId).primaryLabel}
        </span>
      </EnterpriseTableCell>
      <EnterpriseTableCell className="align-top">
        {attachmentLabel(item)}
        {targetId !== null ? (
          <span className="block break-words text-al-text-secondary">
            {formatAzureResourceDisplay(targetId).primaryLabel}
          </span>
        ) : null}
      </EnterpriseTableCell>
      <EnterpriseTableCell className="align-top">
        <RecordedControls item={item} />
        <details className="mt-2">
          <summary className="cursor-pointer">Technical justification</summary>
          <div className="mt-2 space-y-2 whitespace-normal">
            {publicIpAssessmentJustification(item, hasCaptureGaps).map((paragraph) => <p key={paragraph}>{paragraph}</p>)}
          </div>
        </details>
      </EnterpriseTableCell>
      <EnterpriseTableCell className="align-top">
        <details>
          <summary className="cursor-pointer">Evidence references ({item.evidence.length})</summary>
          <div className="mt-2 space-y-2 whitespace-normal">
            <p>Public IP resource <code className="break-all">{item.publicIpResourceId}</code></p>
            {targetId !== null ? (
              <p>Attached resource <code className="break-all">{targetId}</code></p>
            ) : null}
            {item.evidence.length === 0 ? (
              <p>No evidence references were returned for this row.</p>
            ) : (
              <ul className="list-disc space-y-1 pl-4">
                {item.evidence.map((entry, index) => (
                  <li key={`${entry.resourceRowId}:${entry.kind}:${index}`}>
                    {evidenceLabel(entry.kind)} · {entry.provenance === "ObservedFact" ? "Recorded inventory fact" : "Unknown provenance"}
                    <br />
                    Inventory row <code className="break-all">{entry.resourceRowId}</code>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </details>
      </EnterpriseTableCell>
    </EnterpriseTableRow>
  );
}

export function PublicIpAssessmentResults({ assessment }: { readonly assessment: PublicIpAssessment }) {
  const { capturedUtc, captureStatus, hasCaptureGaps, items, totalCount } = assessment;
  const inventoryReadout = hasCaptureGaps
    ? "Incomplete inventory"
    : totalCount === 0 ? "No public IPs recorded in this capture" : "Public IPs recorded in this capture";

  return (
    <section className="space-y-4" aria-label="Assessment results">
      <div className="space-y-2 rounded-md border border-neutral-200 p-4 dark:border-neutral-800">
        <div className="flex flex-wrap items-center gap-2">
          <StatusTag {...infraEvidenceSnapshotCaptureStatusTagProps(captureStatus)} />
          <span className={OPERATOR_TYPOGRAPHY.body}>Inventory captured</span>
          <InfraEvidenceSnapshotCapturedTime capturedUtc={capturedUtc} />
        </div>
        <p className={OPERATOR_TYPOGRAPHY.body}>
          <strong>Inventory result</strong> · {inventoryReadout}
        </p>
        <p className={OPERATOR_TYPOGRAPHY.body}>
          <strong>Observed reachability</strong> · Not assessed. No traffic was sent to these addresses.
          The capture date describes the inventory. The recorded rules do not establish rule precedence or effective firewall behavior.
        </p>
        {hasCaptureGaps ? (
          <p className={OPERATOR_TYPOGRAPHY.body}>
            <strong>Capture gaps</strong> · This assessment may omit addresses, attachments, or controls.
          </p>
        ) : null}
        <details className={OPERATOR_TYPOGRAPHY.helper}>
          <summary className="cursor-pointer">Snapshot reference</summary>
          <code className="break-all">{assessment.snapshotId}</code>
        </details>
      </div>
      {items.length === 0 ? (
        <EnterpriseCompactEmptyState
          title={totalCount === 0 ? "No public IP addresses recorded" : "No results on this page"}
          description={totalCount === 0
            ? "No public IP entries were returned for this capture. This does not establish that the environment has none."
            : "Go back to an earlier page to see the captured entries."}
        />
      ) : (
        <EnterpriseTable ariaLabel="Public IPs recorded in the inventory">
          <EnterpriseTableHead>
            <EnterpriseTableHeadRow>
              <EnterpriseTableHeaderCell>IP address</EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>Recorded attachment</EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>Recorded restrictive controls</EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>Evidence</EnterpriseTableHeaderCell>
            </EnterpriseTableHeadRow>
          </EnterpriseTableHead>
          <EnterpriseTableBody>
            {items.map((item) => <AssessmentRow key={item.publicIpResourceId} item={item} hasCaptureGaps={hasCaptureGaps} />)}
          </EnterpriseTableBody>
        </EnterpriseTable>
      )}
    </section>
  );
}

export function PublicIpAssessmentPagination({
  assessment,
  page,
  onPageChange,
}: {
  readonly assessment: PublicIpAssessment | undefined;
  readonly page: number;
  readonly onPageChange: (page: number) => void;
}) {
  const count = assessment?.items.length ?? 0;
  const start = (page - 1) * (assessment?.pageSize ?? 0) + 1;
  const range = count > 0 ? `${start}–${start + count - 1} of ` : "";

  return (
    <nav aria-label="Assessment pagination" className="flex flex-wrap items-center gap-2">
      <p role="status" className={OPERATOR_TYPOGRAPHY.body}>
        {assessment === undefined ? `Page ${page}` : `Page ${page} · ${range}${assessment.totalCount} recorded`}
      </p>
      <Button type="button" variant="outline" onClick={() => onPageChange(page - 1)} disabled={page <= 1}>
        Previous page
      </Button>
      <Button type="button" variant="outline" onClick={() => onPageChange(page + 1)} disabled={assessment?.hasMore !== true}>
        Next page
      </Button>
    </nav>
  );
}
