import { isArchitectureInventorySnapshotStale, formatArchitectureInventorySnapshotStaleLine } from "@/lib/architecture/architecture-inventory-snapshot-freshness";
import {
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_INFRASTRUCTURE_DRIFT_PATH,
  SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH,
  SECURENOW_REMEDIATION_INSTANCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import {
  SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
  SECURENOW_REMEDIATION_FACTORY_PATH,
} from "@/lib/governance/governance-route-paths";
import type { InfraEvidenceSnapshotSummary } from "@/lib/infra-evidence/infra-evidence-drift-types";
import {
  isInfraEvidenceSnapshotCaptureSucceeded,
  resolveInfraEvidenceSnapshotCaptureStatusPresentation,
} from "@/lib/infra-evidence/infra-evidence-snapshot-capture-status";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { formatRelativeTime } from "@/lib/relative-time";
import {
  resolveSecureNowCollectionPrimaryBlocker,
  type SecureNowCollectionPrimaryBlocker,
} from "@/lib/product-line/securenow-collection-setup-checklist";
import type { SecureNowCollectionMissingInput } from "@/lib/product-line/securenow-collection-missing-reason";
import { SECURENOW_NAV_LABELS } from "@/lib/product-line/securenow-nav-labels";
import {
  SECURENOW_HOME_CARD_COLLECTION,
  SECURENOW_HOME_CARD_PRIORITY,
  SECURENOW_HOME_CARD_VERIFICATION,
  SECURENOW_HOME_CHECKS_FAILED_LINK,
  SECURENOW_HOME_COLLECTION_STATUS_UNAVAILABLE,
  SECURENOW_HOME_CONNECTION_MISSING,
  SECURENOW_HOME_COUNT_LOAD_FAILED_REASON,
  SECURENOW_HOME_CRITICAL_EXPOSURE_OMITTED_REASON,
  SECURENOW_HOME_FIRST_COLLECTION_NOT_SUCCEEDED,
  SECURENOW_HOME_LAST_SUCCESSFUL_COLLECTION_HEADLINE,
  SECURENOW_HOME_LATER_CAPTURE_LOAD_FAILED_REASON,
  SECURENOW_HOME_LOADING_COLLECTION,
  SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE,
  SECURENOW_HOME_NO_SUCCESSFUL_COLLECTION_REASON,
  SECURENOW_HOME_NONE_WAITING_FOR_CHECK,
  SECURENOW_HOME_NOT_ASSESSED_HEADLINE,
  SECURENOW_HOME_NOT_ASSESSED_LABEL,
  SECURENOW_HOME_PRIMARY_CONNECT_SOURCE,
  SECURENOW_HOME_PRIMARY_OPEN_SAMPLE,
  SECURENOW_HOME_PRIMARY_REVIEW_ASSIGNED,
  SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
  SECURENOW_HOME_PRIMARY_REVIEW_PRIORITY,
  SECURENOW_HOME_PRIMARY_REVIEW_VERIFICATION,
  SECURENOW_HOME_PRIMARY_RUN_FIRST_COLLECTION,
  SECURENOW_HOME_PRIMARY_VIEW_ARCHITECTURE,
  SECURENOW_HOME_READ_ONLY_CLAUSE,
  SECURENOW_HOME_SAMPLE_HEADLINE,
  SECURENOW_HOME_VERIFICATION_WAITING_ON_COLLECTION,
} from "@/lib/product-line/securenow-home-workspace-status-copy";

export type SecureNowHomeWorkspacePhase =
  | "loading"
  | "unavailable"
  | "sample"
  | "no-usable-evidence"
  | "collection-incomplete"
  | "live-ready";

/** A count is "known" only after a successful load. Zero is never invented for a failure. */
export type SecureNowHomeCount =
  | { readonly kind: "loading" }
  | { readonly kind: "not-assessed"; readonly reason: string }
  | { readonly kind: "known"; readonly value: number };

export type SecureNowHomeLoadState = "pending" | "error" | "ready";

export type SecureNowHomeLaterCaptureState = "pending" | "error" | "none" | "present";

export type SecureNowHomeStatusLink = {
  readonly label: string;
  readonly href: string;
};

export type SecureNowHomeStatusCard = {
  readonly id: "collection" | "priority-finding" | "verification";
  readonly title: string;
  readonly headingId: string;
  readonly testId: string;
  readonly body: string;
  readonly link: SecureNowHomeStatusLink;
  readonly diagramLink: SecureNowHomeStatusLink | null;
};

export type SecureNowHomeWorkspaceStatus = {
  readonly phase: SecureNowHomeWorkspacePhase;
  readonly workspaceLabel: string | null;
  readonly headline: string;
  readonly detail: string | null;
  readonly primaryAction: SecureNowHomeStatusLink | null;
  readonly readOnlyClause: string;
  readonly announceAlert: boolean;
  readonly cards: readonly SecureNowHomeStatusCard[];
};

export type SecureNowHomeWorkspaceStatusInput = {
  readonly nowUtc: Date;
  readonly isSampleWorkspace: boolean;
  readonly workspaceLabel: string | null;
  readonly snapshotsState: SecureNowHomeLoadState;
  readonly snapshotsErrorMessage: string | null;
  /** Newest snapshot first, matching the snapshots list API. */
  readonly snapshots: readonly InfraEvidenceSnapshotSummary[];
  readonly collectionSetupState: SecureNowHomeLoadState;
  readonly collectionSetup: SecureNowCollectionMissingInput | null;
  readonly partialCapture: boolean;
  readonly partialCaptureHref: string;
  readonly assigned: SecureNowHomeCount;
  readonly criticalExposure: SecureNowHomeCount;
  readonly awaitingVerification: SecureNowHomeCount;
  readonly verificationFailed: SecureNowHomeCount;
  readonly laterCaptureState: SecureNowHomeLaterCaptureState;
  readonly firstRankedPathId: string | null;
  readonly rankedPathsState: SecureNowHomeLoadState;
};

const PARTIAL_CAPTURE_DESCRIPTION = resolveInfraEvidenceSnapshotCaptureStatusPresentation("Partial").description;

function navLabel(href: string, fallback: string): string {
  return SECURENOW_NAV_LABELS[href] ?? fallback;
}

function notAssessedSentence(reason: string): string {
  return `${SECURENOW_HOME_NOT_ASSESSED_LABEL}. ${reason}`;
}

function rankedPathHref(pathId: string | null): string {
  const trimmed = pathId?.trim() ?? "";

  if (trimmed.length === 0) {
    return SECURENOW_REMEDIATION_FACTORY_PATH;
  }

  return `${SECURENOW_REMEDIATION_FACTORY_PATH}?pathId=${encodeURIComponent(trimmed)}`;
}

function verificationHref(failed: SecureNowHomeCount): string {
  if (failed.kind === "known" && failed.value > 0) {
    return `${SECURENOW_REMEDIATION_INSTANCES_PATH}?status=VerificationFailed`;
  }

  return SECURENOW_REMEDIATION_INSTANCES_PATH;
}

function isConnectionStep(stepId: string): boolean {
  return stepId === "provider" || stepId === "subscription";
}

function findSucceededSnapshot(
  snapshots: readonly InfraEvidenceSnapshotSummary[],
): InfraEvidenceSnapshotSummary | null {
  return snapshots.find((snapshot) => isInfraEvidenceSnapshotCaptureSucceeded(snapshot.captureStatus)) ?? null;
}

function gapDescription(snapshot: InfraEvidenceSnapshotSummary): string | null {
  const presentation = resolveInfraEvidenceSnapshotCaptureStatusPresentation(snapshot.captureStatus);

  if (presentation.kind === "ready") {
    return null;
  }

  return presentation.description;
}

function subscriptionLabel(snapshots: readonly InfraEvidenceSnapshotSummary[]): string | null {
  const names = [...new Set(
    snapshots
      .map((snapshot) => snapshot.subscriptionName?.trim() ?? "")
      .filter((name) => name.length > 0),
  )];

  if (names.length === 0) {
    return null;
  }

  if (names.length === 1) {
    return names[0] ?? null;
  }

  return `${names.length} subscriptions`;
}

function collectedAtLabel(
  snapshot: InfraEvidenceSnapshotSummary | null,
  nowUtc: Date,
): string | null {
  const capturedUtc = snapshot?.capturedUtc ?? null;

  if (capturedUtc === null || capturedUtc.trim().length === 0) {
    return null;
  }

  return formatRelativeTime(capturedUtc, nowUtc.getTime());
}

function incompleteDetail(input: SecureNowHomeWorkspaceStatusInput): string {
  const latest = input.snapshots[0] ?? null;

  if (latest !== null) {
    const gap = gapDescription(latest);

    if (gap !== null) {
      return gap;
    }
  }

  if (input.partialCapture) {
    return PARTIAL_CAPTURE_DESCRIPTION;
  }

  const capturedUtc = latest?.capturedUtc ?? null;

  if (capturedUtc !== null && capturedUtc.trim().length > 0 && isArchitectureInventorySnapshotStale(capturedUtc, input.nowUtc)) {
    return formatArchitectureInventorySnapshotStaleLine(capturedUtc);
  }

  return SECURENOW_HOME_FIRST_COLLECTION_NOT_SUCCEEDED;
}

function collectionStatusHref(input: SecureNowHomeWorkspaceStatusInput): string {
  if (input.partialCapture) {
    return input.partialCaptureHref;
  }

  return CLOUD_CONNECTIONS_PATH;
}

/**
 * Succeeded-but-old captures are incomplete. The freshness window is the same one
 * architecture inventory already uses, so Home does not invent a second stale rule.
 */
function isCollectionIncomplete(input: SecureNowHomeWorkspaceStatusInput): boolean {
  const latest = input.snapshots[0] ?? null;

  if (latest === null) {
    return false;
  }

  if (input.partialCapture || !isInfraEvidenceSnapshotCaptureSucceeded(latest.captureStatus)) {
    return true;
  }

  const presentation = resolveInfraEvidenceSnapshotCaptureStatusPresentation(latest.captureStatus);

  if (presentation.kind !== "ready") {
    return true;
  }

  return isArchitectureInventorySnapshotStale(latest.capturedUtc, input.nowUtc);
}

function resolveSecureNowHomeWorkspacePhase(
  input: SecureNowHomeWorkspaceStatusInput,
): SecureNowHomeWorkspacePhase {
  if (input.isSampleWorkspace) {
    return "sample";
  }

  if (input.snapshotsState === "pending") {
    return "loading";
  }

  if (input.snapshotsState === "error") {
    return "unavailable";
  }

  if (findSucceededSnapshot(input.snapshots) === null) {
    return "no-usable-evidence";
  }

  if (isCollectionIncomplete(input)) {
    return "collection-incomplete";
  }

  return "live-ready";
}

function diagramLink(input: SecureNowHomeWorkspaceStatusInput): SecureNowHomeStatusLink | null {
  if (findSucceededSnapshot(input.snapshots) === null) {
    return null;
  }

  const scope = subscriptionLabel(input.snapshots) ?? "this scope";

  return {
    label: `Diagram for ${scope}`,
    href: SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  };
}

function collectionNeedsReview(input: SecureNowHomeWorkspaceStatusInput, phase: SecureNowHomeWorkspacePhase): boolean {
  if (phase === "no-usable-evidence" || phase === "unavailable" || phase === "collection-incomplete" || phase === "loading") {
    return true;
  }

  const latest = input.snapshots[0] ?? null;

  if (latest === null || input.partialCapture) {
    return true;
  }

  if (gapDescription(latest) !== null) {
    return true;
  }

  return isArchitectureInventorySnapshotStale(latest.capturedUtc, input.nowUtc);
}

function collectionLink(input: SecureNowHomeWorkspaceStatusInput, phase: SecureNowHomeWorkspacePhase): SecureNowHomeStatusLink {
  if (collectionNeedsReview(input, phase)) {
    return {
      label: navLabel(CLOUD_CONNECTIONS_PATH, "Azure connections"),
      href: collectionStatusHref(input),
    };
  }

  return {
    label: navLabel(SECURENOW_INFRASTRUCTURE_DRIFT_PATH, "Changes & drift"),
    href: SECURENOW_INFRASTRUCTURE_DRIFT_PATH,
  };
}

function priorityLink(input: SecureNowHomeWorkspaceStatusInput): SecureNowHomeStatusLink {
  if (input.assigned.kind === "known" && input.assigned.value > 0) {
    return {
      label: navLabel(SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH, "My findings"),
      href: SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
    };
  }

  return {
    label: navLabel(SECURENOW_REMEDIATION_FACTORY_PATH, "Priorities & waves"),
    href: rankedPathHref(input.firstRankedPathId),
  };
}

function verificationLink(input: SecureNowHomeWorkspaceStatusInput): SecureNowHomeStatusLink {
  const href = verificationHref(input.verificationFailed);
  const label = input.verificationFailed.kind === "known" && input.verificationFailed.value > 0
    ? SECURENOW_HOME_CHECKS_FAILED_LINK
    : navLabel(SECURENOW_REMEDIATION_INSTANCES_PATH, "Remediation tracker");

  return { label, href };
}

function evidenceWithheld(phase: SecureNowHomeWorkspacePhase): boolean {
  return phase === "no-usable-evidence" || phase === "unavailable" || phase === "loading";
}

function priorityBody(input: SecureNowHomeWorkspaceStatusInput, phase: SecureNowHomeWorkspacePhase): string {
  if (phase === "unavailable") {
    return notAssessedSentence(input.snapshotsErrorMessage ?? SECURENOW_HOME_COLLECTION_STATUS_UNAVAILABLE);
  }

  if (phase === "no-usable-evidence" || phase === "loading") {
    return notAssessedSentence(SECURENOW_HOME_NO_SUCCESSFUL_COLLECTION_REASON);
  }

  if (input.assigned.kind === "loading") {
    return SECURENOW_HOME_LOADING_COLLECTION;
  }

  if (input.assigned.kind === "not-assessed") {
    return notAssessedSentence(input.assigned.reason);
  }

  const assignedSentence = input.assigned.value === 0
    ? "None assigned to you."
    : `${input.assigned.value} assigned to you.`;

  if (input.criticalExposure.kind === "loading") {
    return assignedSentence;
  }

  if (input.criticalExposure.kind === "not-assessed") {
    return `${assignedSentence} ${notAssessedSentence(input.criticalExposure.reason)}`;
  }

  const criticalSentence = input.criticalExposure.value === 0
    ? "No critical exposure."
    : `${input.criticalExposure.value} with critical exposure.`;
  const inspectSentence = input.assigned.value === 0
    ? " Open Priorities & waves to inspect a ranked path."
    : "";

  return `${assignedSentence} ${criticalSentence}${inspectSentence}`;
}

function verificationBody(input: SecureNowHomeWorkspaceStatusInput, phase: SecureNowHomeWorkspacePhase): string {
  if (phase === "unavailable") {
    return notAssessedSentence(input.snapshotsErrorMessage ?? SECURENOW_HOME_COLLECTION_STATUS_UNAVAILABLE);
  }

  if (evidenceWithheld(phase)) {
    return notAssessedSentence(SECURENOW_HOME_NO_SUCCESSFUL_COLLECTION_REASON);
  }

  if (input.laterCaptureState === "pending" || input.awaitingVerification.kind === "loading" || input.verificationFailed.kind === "loading") {
    return SECURENOW_HOME_LOADING_COLLECTION;
  }

  if (input.laterCaptureState === "error") {
    return notAssessedSentence(SECURENOW_HOME_LATER_CAPTURE_LOAD_FAILED_REASON);
  }

  if (input.awaitingVerification.kind === "not-assessed") {
    return notAssessedSentence(input.awaitingVerification.reason);
  }

  if (input.verificationFailed.kind === "not-assessed") {
    return notAssessedSentence(input.verificationFailed.reason);
  }

  const awaiting = input.awaitingVerification.value;
  const failed = input.verificationFailed.value;
  const knownWork = `${awaiting} waiting for a check. ${failed} check${failed === 1 ? "" : "s"} failed.`;

  if (input.laterCaptureState === "none") {
    return awaiting === 0 && failed === 0
      ? SECURENOW_HOME_VERIFICATION_WAITING_ON_COLLECTION
      : `${SECURENOW_HOME_VERIFICATION_WAITING_ON_COLLECTION} ${knownWork}`;
  }

  return awaiting === 0 && failed === 0 ? SECURENOW_HOME_NONE_WAITING_FOR_CHECK : knownWork;
}

function collectionBody(input: SecureNowHomeWorkspaceStatusInput, phase: SecureNowHomeWorkspacePhase): string {
  const scope = subscriptionLabel(input.snapshots);
  const succeeded = findSucceededSnapshot(input.snapshots);
  const when = collectedAtLabel(succeeded ?? input.snapshots[0] ?? null, input.nowUtc);

  if (phase === "sample") {
    const sampleFacts = [scope, when].filter((part): part is string => part !== null).join(", ");

    if (input.snapshotsState === "error") {
      return `${SECURENOW_HOME_SAMPLE_HEADLINE} ${notAssessedSentence(input.snapshotsErrorMessage ?? SECURENOW_HOME_COLLECTION_STATUS_UNAVAILABLE)}`;
    }

    if (sampleFacts.length === 0) {
      return SECURENOW_HOME_SAMPLE_HEADLINE;
    }

    return `${SECURENOW_HOME_SAMPLE_HEADLINE} ${sampleFacts}.`;
  }

  if (phase === "unavailable") {
    return notAssessedSentence(input.snapshotsErrorMessage ?? SECURENOW_HOME_COLLECTION_STATUS_UNAVAILABLE);
  }

  if (phase === "loading" || phase === "no-usable-evidence") {
    return notAssessedSentence(SECURENOW_HOME_NO_SUCCESSFUL_COLLECTION_REASON);
  }

  if (phase === "collection-incomplete") {
    const whenClause = when !== null ? ` Last successful collection ${when}.` : "";

    return `${SECURENOW_HOME_LAST_SUCCESSFUL_COLLECTION_HEADLINE}${whenClause} ${incompleteDetail(input)}`;
  }

  const scopeClause = scope ?? "This scope";
  const whenClause = when !== null ? `collected ${when}` : "collection time was not stored";

  return `${scopeClause}, ${whenClause}. Live evidence.`;
}

function buildCards(input: SecureNowHomeWorkspaceStatusInput, phase: SecureNowHomeWorkspacePhase): readonly SecureNowHomeStatusCard[] {
  const diagram = phase === "loading" || phase === "unavailable" || phase === "no-usable-evidence"
    ? null
    : diagramLink(input);

  return [
    {
      id: "collection",
      title: SECURENOW_HOME_CARD_COLLECTION,
      headingId: "securenow-home-workspace-status-collection-heading",
      testId: "securenow-home-workspace-status-collection",
      body: collectionBody(input, phase),
      link: collectionLink(input, phase),
      diagramLink: diagram,
    },
    {
      id: "priority-finding",
      title: SECURENOW_HOME_CARD_PRIORITY,
      headingId: "securenow-home-workspace-status-priority-heading",
      testId: "securenow-home-workspace-status-priority",
      body: priorityBody(input, phase),
      link: priorityLink(input),
      diagramLink: null,
    },
    {
      id: "verification",
      title: SECURENOW_HOME_CARD_VERIFICATION,
      headingId: "securenow-home-workspace-status-verification-heading",
      testId: "securenow-home-workspace-status-verification",
      body: verificationBody(input, phase),
      link: verificationLink(input),
      diagramLink: null,
    },
  ];
}

function noEvidencePrimary(input: SecureNowHomeWorkspaceStatusInput): SecureNowHomeStatusLink | null {
  if (input.collectionSetupState === "pending") {
    return null;
  }

  if (input.collectionSetupState === "error" || input.collectionSetup === null) {
    return {
      label: SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
      href: CLOUD_CONNECTIONS_PATH,
    };
  }

  const blocker = resolveSecureNowCollectionPrimaryBlocker(input.collectionSetup);

  if (blocker !== null && isConnectionStep(blocker.stepId)) {
    return {
      label: SECURENOW_HOME_PRIMARY_CONNECT_SOURCE,
      href: blocker.recoveryHref,
    };
  }

  return {
    label: SECURENOW_HOME_PRIMARY_RUN_FIRST_COLLECTION,
    href: blocker?.recoveryHref ?? SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH,
  };
}

function noEvidenceDetail(input: SecureNowHomeWorkspaceStatusInput): string {
  if (input.collectionSetupState === "pending") {
    return SECURENOW_HOME_LOADING_COLLECTION;
  }

  if (input.collectionSetupState === "error" || input.collectionSetup === null) {
    return SECURENOW_HOME_COLLECTION_STATUS_UNAVAILABLE;
  }

  const blocker: SecureNowCollectionPrimaryBlocker | null = resolveSecureNowCollectionPrimaryBlocker(input.collectionSetup);

  if (blocker !== null && isConnectionStep(blocker.stepId)) {
    return SECURENOW_HOME_CONNECTION_MISSING;
  }

  const latest = input.snapshots[0] ?? null;
  const gap = latest === null ? null : gapDescription(latest);

  if (gap !== null) {
    return gap;
  }

  return SECURENOW_HOME_FIRST_COLLECTION_NOT_SUCCEEDED;
}

function liveFact(input: SecureNowHomeWorkspaceStatusInput): string | null {
  if (input.assigned.kind === "loading" || input.rankedPathsState === "pending") {
    return null;
  }

  if (input.assigned.kind === "known" && input.assigned.value > 0) {
    return `${input.assigned.value} assigned to you.`;
  }

  const pathId = input.firstRankedPathId?.trim() ?? "";

  if (input.rankedPathsState === "ready" && pathId.length > 0) {
    return "A ranked path is ready to review.";
  }

  if (input.assigned.kind === "not-assessed") {
    return notAssessedSentence(input.assigned.reason);
  }

  if (
    (input.awaitingVerification.kind === "known" && input.awaitingVerification.value > 0)
    || (input.verificationFailed.kind === "known" && input.verificationFailed.value > 0)
  ) {
    return "Verification is waiting.";
  }

  return "No assigned finding is waiting.";
}

function liveHeadline(input: SecureNowHomeWorkspaceStatusInput): string {
  const scope = subscriptionLabel(input.snapshots) ?? "This scope";
  const when = collectedAtLabel(input.snapshots[0] ?? null, input.nowUtc);
  const whenClause = when !== null ? `collected ${when}` : "collection time was not stored";
  const fact = liveFact(input);

  if (fact === null) {
    return `${scope}, ${whenClause}.`;
  }

  return `${scope}, ${whenClause}. ${fact}`;
}

function livePrimary(input: SecureNowHomeWorkspaceStatusInput): SecureNowHomeStatusLink | null {
  if (input.assigned.kind === "loading") {
    return null;
  }

  if (input.assigned.kind === "known" && input.assigned.value > 0) {
    return {
      label: SECURENOW_HOME_PRIMARY_REVIEW_ASSIGNED,
      href: SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
    };
  }

  if (input.rankedPathsState === "pending") {
    return null;
  }

  const pathId = input.firstRankedPathId?.trim() ?? "";

  if (input.rankedPathsState === "ready" && pathId.length > 0) {
    return {
      label: SECURENOW_HOME_PRIMARY_REVIEW_PRIORITY,
      href: rankedPathHref(pathId),
    };
  }

  if (input.awaitingVerification.kind === "loading" || input.verificationFailed.kind === "loading") {
    return null;
  }

  if (
    (input.awaitingVerification.kind === "known" && input.awaitingVerification.value > 0)
    || (input.verificationFailed.kind === "known" && input.verificationFailed.value > 0)
  ) {
    return {
      label: SECURENOW_HOME_PRIMARY_REVIEW_VERIFICATION,
      href: verificationHref(input.verificationFailed),
    };
  }

  if (
    input.rankedPathsState === "error"
    || input.awaitingVerification.kind === "not-assessed"
    || input.verificationFailed.kind === "not-assessed"
  ) {
    return {
      label: SECURENOW_HOME_PRIMARY_REVIEW_PRIORITY,
      href: SECURENOW_REMEDIATION_FACTORY_PATH,
    };
  }

  return {
    label: SECURENOW_HOME_PRIMARY_VIEW_ARCHITECTURE,
    href: SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  };
}

function samplePrimary(input: SecureNowHomeWorkspaceStatusInput): SecureNowHomeStatusLink | null {
  if (input.rankedPathsState === "pending") {
    return null;
  }

  return {
    label: SECURENOW_HOME_PRIMARY_OPEN_SAMPLE,
    href: rankedPathHref(input.rankedPathsState === "ready" ? input.firstRankedPathId : null),
  };
}

function shell(
  input: SecureNowHomeWorkspaceStatusInput,
  phase: SecureNowHomeWorkspacePhase,
  headline: string,
  detail: string | null,
  primaryAction: SecureNowHomeStatusLink | null,
  announceAlert: boolean,
): SecureNowHomeWorkspaceStatus {
  return {
    phase,
    workspaceLabel: input.workspaceLabel,
    headline,
    detail,
    primaryAction,
    readOnlyClause: SECURENOW_HOME_READ_ONLY_CLAUSE,
    announceAlert,
    cards: buildCards(input, phase),
  };
}

export function resolveSecureNowHomeWorkspaceStatus(
  input: SecureNowHomeWorkspaceStatusInput,
): SecureNowHomeWorkspaceStatus {
  const phase = resolveSecureNowHomeWorkspacePhase(input);

  switch (phase) {
    case "loading":
      return shell(input, phase, SECURENOW_HOME_LOADING_COLLECTION, null, null, false);
    case "unavailable":
      return shell(
        input,
        phase,
        SECURENOW_HOME_NOT_ASSESSED_HEADLINE,
        input.snapshotsErrorMessage ?? SECURENOW_HOME_COLLECTION_STATUS_UNAVAILABLE,
        {
          label: SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
          href: CLOUD_CONNECTIONS_PATH,
        },
        true,
      );
    case "sample":
      return shell(input, phase, SECURENOW_HOME_SAMPLE_HEADLINE, null, samplePrimary(input), false);
    case "no-usable-evidence":
      return shell(
        input,
        phase,
        SECURENOW_HOME_NO_LIVE_EVIDENCE_HEADLINE,
        noEvidenceDetail(input),
        noEvidencePrimary(input),
        false,
      );
    case "collection-incomplete":
      return shell(
        input,
        phase,
        SECURENOW_HOME_LAST_SUCCESSFUL_COLLECTION_HEADLINE,
        incompleteDetail(input),
        {
          label: SECURENOW_HOME_PRIMARY_REVIEW_COLLECTION,
          href: collectionStatusHref(input),
        },
        false,
      );
    case "live-ready":
      return shell(input, phase, liveHeadline(input), null, livePrimary(input), false);
    default: {
      const exhaustive: never = phase;

      throw new Error(`Unhandled SecureNow home workspace phase: ${String(exhaustive)}`);
    }
  }
}

/** When true, SecureNow home must not show environment context or counted work links yet. */
export function isSecureNowHomeWorkSummaryWithheld(phase: SecureNowHomeWorkspacePhase): boolean {
  return evidenceWithheld(phase);
}

export function secureNowHomeCountFromQuery(input: {
  readonly isPending: boolean;
  readonly isError: boolean;
  readonly value: number | null | undefined;
  readonly reason?: string;
}): SecureNowHomeCount {
  if (input.isPending) {
    return { kind: "loading" };
  }

  if (input.isError || input.value === null || input.value === undefined || !Number.isFinite(input.value) || input.value < 0) {
    return {
      kind: "not-assessed",
      reason: input.reason ?? SECURENOW_HOME_COUNT_LOAD_FAILED_REASON,
    };
  }

  return { kind: "known", value: input.value };
}

export function secureNowHomeCriticalExposureCount(value: number | null | undefined, queryFailed: boolean, isPending: boolean): SecureNowHomeCount {
  if (isPending) {
    return { kind: "loading" };
  }

  if (queryFailed) {
    return { kind: "not-assessed", reason: SECURENOW_HOME_COUNT_LOAD_FAILED_REASON };
  }

  if (value === null || value === undefined) {
    return { kind: "not-assessed", reason: SECURENOW_HOME_CRITICAL_EXPOSURE_OMITTED_REASON };
  }

  return secureNowHomeCountFromQuery({ isPending: false, isError: false, value });
}
