"use client";

import { cn } from "@/lib/utils";
import { AlertTriangle, CheckCircle2, CircleDashed } from "lucide-react";
import Link from "next/link";
import { useEffect, useState } from "react";

import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { Card, CardContent, CardHeader } from "@/components/ui/card";
import { StatusTag } from "@/components/ui/status-tag";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import { GovernanceFindingsQueueQuietEnginesHint } from "@/app/(operator)/governance/findings/GovernanceFindingsQueueQuietEnginesHint";
import { useEffectiveWorkingCareerRehearsalDoor } from "@/hooks/use-effective-working-career-rehearsal-door";
import { useHealthReadySummaryQuery } from "@/hooks/use-health-ready-summary-query";
import { getPreFinalizeChecklist } from "@/lib/api/pre-finalize-checklist";
import { resolveHonestyWorkingCareerRehearsalDoor } from "@/lib/governance/working-career-rehearsal-door-stamp";
import { shouldSuppressReadyToFinalizeForCareerHonesty } from "@/lib/runs/run-pipeline-finalize-blocked-honesty";
import type { StructuralExecutionModeInput } from "@/lib/structural-execution-mode";
import { isApiRequestError } from "@/lib/api-request-error";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import {
  OPERATOR_CARD,
  OPERATOR_LINK,
  OPERATOR_TYPOGRAPHY,
  type EnterpriseStatusKind,
} from "@/lib/design-tokens";
import { POLICY_PACK_COVERAGE_PROOF_ITEM_ID } from "@/lib/governance/policy-pack-coverage-proof-detail";
import { resolvePolicyPackCoverageProofDisplay } from "@/lib/governance/policy-pack-coverage-proof-display";
import { AGENTIC_AI_MCP_POLICY_PACK_DISPLAY_NAME } from "@/lib/policy/agentic-ai-mcp-policy-pack";
import { buildAgenticAiMcpPackDetailHref } from "@/lib/policy/agentic-ai-mcp-pack-detail-href";
import { buildPolicyPacksHrefWithReviewId } from "@/lib/policy-packs-review-handoff";
import { preFinalizeChecklistBlockedReason } from "@/lib/runs/pre-finalize-checklist-blocked-reason";
import type {
  PreFinalizeChecklistItem,
  PreFinalizeChecklistItemStatus,
} from "@/types/pre-finalize-checklist";

export type PreFinalizeChecklistPanelProps = {
  readonly runId: string;
  readonly manifestFinalized: boolean;
  readonly workingCareerRehearsalDoor?: string | null;
  readonly structuralExecutionMode?: StructuralExecutionModeInput;
};

function statusTagKind(status: PreFinalizeChecklistItemStatus): EnterpriseStatusKind {
  switch (status) {
    case "Clear":
      return "ready";
    case "Advisory":
      return "needs-attention";
    case "Blocking":
      return "blocked";
    default:
      return "neutral";
  }
}

function statusLabel(status: PreFinalizeChecklistItemStatus): string {
  switch (status) {
    case "Clear":
      return "Clear";
    case "Advisory":
      return "Advisory";
    case "Blocking":
      return "Blocking";
    default:
      return status;
  }
}

function StatusIcon({ status }: { readonly status: PreFinalizeChecklistItemStatus }): React.JSX.Element {
  if (status === "Clear") {
    return <CheckCircle2 className="size-4 text-emerald-600" aria-hidden />;
  }

  if (status === "Blocking") {
    return <AlertTriangle className="size-4 text-destructive" aria-hidden />;
  }

  return <CircleDashed className="size-4 text-amber-600" aria-hidden />;
}

function ChecklistRow({
  item,
  runId,
}: {
  readonly item: PreFinalizeChecklistItem;
  readonly runId: string;
}): React.JSX.Element {
  const coverageProofDetail =
    item.itemId === POLICY_PACK_COVERAGE_PROOF_ITEM_ID
      ? resolvePolicyPackCoverageProofDisplay(item)
      : null;

  const agenticPolicyPackId = coverageProofDetail?.agenticPolicyPackId;

  const proofDispositionHref = agenticPolicyPackId
    ? buildAgenticAiMcpPackDetailHref(agenticPolicyPackId, runId)
    : buildPolicyPacksHrefWithReviewId(runId, "/governance/policy-packs");

  return (
    <li className="flex items-start gap-3 rounded-md border border-border/60 px-3 py-3">
      <StatusIcon status={item.status} />
      <div className="min-w-0 flex-1 space-y-1">
        <div className="flex flex-wrap items-center gap-2">
          <p className={cn(OPERATOR_TYPOGRAPHY.cardTitle, "text-sm")}>{item.title}</p>
          <StatusTag kind={statusTagKind(item.status)} label={statusLabel(item.status)} />
          {item.count > 0 ? (
            <span className={cn(OPERATOR_TYPOGRAPHY.helper, "text-muted-foreground")}>
              {item.count}
            </span>
          ) : null}
        </div>
        {coverageProofDetail ? (
          <div className="space-y-2">
            <p className={cn(OPERATOR_TYPOGRAPHY.helper, "text-muted-foreground")}>
              {coverageProofDetail.headline}
            </p>
            {coverageProofDetail.unprovenRuleSummaries.length > 0 ? (
              <div>
                <p className={cn(OPERATOR_TYPOGRAPHY.helper, "font-medium text-foreground")}>
                  AI-06 rules needing proof
                </p>
                <ul
                  className={cn(
                    OPERATOR_TYPOGRAPHY.helper,
                    "mt-1 list-disc space-y-1 pl-5 text-muted-foreground",
                  )}
                  data-testid="policy-pack-coverage-unproven-rules"
                >
                  {coverageProofDetail.unprovenRuleSummaries.map((summary) => (
                    <li key={summary}>{summary}</li>
                  ))}
                </ul>
                <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                  <Link
                    className={OPERATOR_LINK.inline}
                    data-testid="policy-pack-coverage-proof-disposition-link"
                    href={proofDispositionHref}
                  >
                    Open {AGENTIC_AI_MCP_POLICY_PACK_DISPLAY_NAME} proof table
                  </Link>
                  {" "}
                  {coverageProofDetail?.agenticPolicyPackId
                    ? "(pack detail, this review scoped)."
                    : "(policy packs hub, this review scoped)."}
                </p>
              </div>
            ) : null}
          </div>
        ) : item.detail ? (
          <p className={cn(OPERATOR_TYPOGRAPHY.helper, "text-muted-foreground")}>{item.detail}</p>
        ) : null}
      </div>
    </li>
  );
}

export function PreFinalizeChecklistPanel(props: PreFinalizeChecklistPanelProps): React.JSX.Element | null {
  if (props.manifestFinalized) {
    return null;
  }

  return <ActivePreFinalizeChecklist key={props.runId} {...props} />;
}

function ActivePreFinalizeChecklist({
  runId,
  workingCareerRehearsalDoor,
  structuralExecutionMode,
}: Omit<PreFinalizeChecklistPanelProps, "manifestFinalized">): React.JSX.Element {
  const { isWorkingMode } = useWorkspaceMode();
  const { effectiveDoor } = useEffectiveWorkingCareerRehearsalDoor();
  const healthQuery = useHealthReadySummaryQuery({ enabled: isWorkingMode });
  const suppressReadyLabel = shouldSuppressReadyToFinalizeForCareerHonesty({
    workingDesk: isWorkingMode,
    preCommitGateEnabled: healthQuery.data?.preCommitGateEnabled,
    structuralExecutionMode,
    effectiveWorkingCareerRehearsalDoor: resolveHonestyWorkingCareerRehearsalDoor({
      stampedDoor: workingCareerRehearsalDoor,
      liveDoor: effectiveDoor,
    }),
  });
  const [checklist, setChecklist] = useState<Awaited<ReturnType<typeof getPreFinalizeChecklist>> | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  useEffect(() => {
    let ignore = false;

    async function loadChecklist() {
      try {
        const response = await getPreFinalizeChecklist(runId);
        if (!ignore) {
          setChecklist(response);
        }
      } catch (error: unknown) {
        if (!ignore) {
          const failure = toApiLoadFailure(error);
          setLoadError(preFinalizeChecklistBlockedReason(failure) ?? (isApiRequestError(error) ? error.message : "Unable to load pre-finalize checklist."));
        }
      } finally {
        if (!ignore) {
          setLoading(false);
        }
      }
    }

    void loadChecklist();

    return () => { ignore = true; };
  }, [runId]);

  return (
    <Card className={OPERATOR_CARD.body}>
      <CardHeader className="space-y-1">
        <div className="flex flex-wrap items-center gap-2">
          <h3 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Pre-finalize checklist</h3>
          {checklist ? (
            <StatusTag
              kind={checklist.readyToFinalize && !suppressReadyLabel ? "ready" : "needs-attention"}
              label={
                checklist.readyToFinalize && !suppressReadyLabel
                  ? "Ready to finalize"
                  : "Review before finalize"
              }
            />
          ) : null}
        </div>
        <p className={cn(OPERATOR_TYPOGRAPHY.helper, "text-muted-foreground")}>
          Human approval gates and advisory checks before sealing the architecture package.
        </p>
        <GovernanceFindingsQueueQuietEnginesHint scopedRunId={runId} />
      </CardHeader>
      <CardContent>
        {loading ? <OperatorLoadingNotice>Loading pre-finalize checklist…</OperatorLoadingNotice> : null}
        {loadError ? (
          <OperatorApiProblem problem={null} fallbackMessage={loadError} variant="warning" />
        ) : null}
        {!loading && !loadError && checklist ? (
          <ul className="space-y-2" data-testid="pre-finalize-checklist-items">
            {checklist.items.map((item) => (
              <ChecklistRow key={item.itemId} item={item} runId={runId} />
            ))}
          </ul>
        ) : null}
      </CardContent>
    </Card>
  );
}
