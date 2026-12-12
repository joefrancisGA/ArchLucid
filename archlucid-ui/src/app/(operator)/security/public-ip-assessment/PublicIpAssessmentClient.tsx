"use client";

import { skipToken, useQuery } from "@tanstack/react-query";
import { type FormEvent, useMemo, useState } from "react";

import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { isApiRequestError } from "@/lib/api-request-error";
import { downloadScopedProxyFileGet } from "@/lib/api/downloads-blob-trigger-scoped-proxy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { OperatorScopeQueryKey } from "@/lib/operator/operator-scope-query-key";

import { PUBLIC_IP_ASSESSMENT_AWAITING_SNAPSHOT_LINE, PUBLIC_IP_ASSESSMENT_LOAD_FAILURE_NOT_EMPTY_CAPTURE_LINE } from "@/lib/product-line/public-ip-assessment-empty-and-load-honesty-copy";

import { fetchPublicIpAssessment, parsePublicIpAssessmentSnapshotId } from "./public-ip-assessment-api";
import { FreeArchitectureDiagramView } from "./FreeArchitectureDiagramView";
import { PublicIpAssessmentPagination, PublicIpAssessmentResults } from "./PublicIpAssessmentResults";

function describeLoadError(error: unknown): string {
  const status = isApiRequestError(error) ? error.httpStatus : null;

  switch (status) {
    case 404:
      return "This assessment is unavailable in the current scope. Check the snapshot ID and your preview access.";
    case 401:
    case 403:
      return "You don’t have access to this assessment. Sign in with read access to the selected scope.";
    case 409:
      return "SecureNow couldn’t verify the snapshot evidence. No assessment is displayed.";
    default:
      return "SecureNow couldn’t load the assessment. Try again.";
  }
}

function FreeArchitectureDiagramDownload({ snapshotId }: { readonly snapshotId: string }) {
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  async function download() {
    const id = parsePublicIpAssessmentSnapshotId(snapshotId);
    if (id === null) {
      return;
    }
    setBusy(true);
    setFailed(false);
    try {
      await downloadScopedProxyFileGet(`/api/proxy/v1/securenow/free/architecture-diagram/${id}`, {
        accept: "text/x-mermaid",
        defaultFileName: `architecture-${id}.mmd`,
        expectedContentTypePrefixes: ["text/x-mermaid"],
      });
    } catch {
      setFailed(true);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="space-y-2">
      <Button type="button" variant="outline" disabled={busy} onClick={() => void download()}>
        {busy ? "Preparing diagram…" : "Download recorded architecture"}
      </Button>
      {failed ? <p role="alert" className={OPERATOR_TYPOGRAPHY.helper}>
        The architecture diagram is unavailable for this snapshot and scope.
      </p> : null}
    </div>
  );
}

function ScopedAssessment({
  initialSnapshotId,
  scopeKey,
  diagramEnabled,
}: {
  readonly initialSnapshotId: string;
  readonly scopeKey: OperatorScopeQueryKey;
  readonly diagramEnabled: boolean;
}) {
  const preloadedSnapshotId = useMemo(
    () => parsePublicIpAssessmentSnapshotId(initialSnapshotId),
    [initialSnapshotId],
  );
  const [draft, setDraft] = useState(initialSnapshotId);
  const [snapshotId, setSnapshotId] = useState(() => preloadedSnapshotId);
  const [page, setPage] = useState(1);
  const [snapshotFormExpanded, setSnapshotFormExpanded] = useState(() => preloadedSnapshotId === null);
  const validDraft = parsePublicIpAssessmentSnapshotId(draft);

  const assessment = useQuery({
    queryKey: ["securenow-free-public-ip-assessment", scopeKey, snapshotId, page],
    queryFn: snapshotId === null
      ? skipToken
      : ({ signal }) => fetchPublicIpAssessment(snapshotId, page, signal),
    retry: false,
    refetchOnWindowFocus: true,
    staleTime: 0,
    gcTime: 0,
  });

  const collapsePreloadedSnapshotForm = preloadedSnapshotId !== null
    && snapshotId === preloadedSnapshotId
    && assessment.data !== undefined
    && !assessment.isError
    && !snapshotFormExpanded;

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (validDraft === null) {
      return;
    }

    if (validDraft === snapshotId && page === 1) {
      void assessment.refetch();
    } else {
      setPage(1);
      setSnapshotId(validDraft);
    }
  }

  return (
    <OperatorPageContainer variant="dashboard">
      <OperatorPageHeader
        eyebrow="SecureNow free preview"
        title="Public IP assessment"
        subtitle="Review public IP addresses and their recorded configuration in a stored Azure inventory snapshot."
        claimDiscipline="Live reachability is not assessed. Recorded restrictions do not establish whether traffic can reach an address."
      />
      <div className="space-y-4" data-testid="securenow-free-public-ip-assessment">
        {collapsePreloadedSnapshotForm && snapshotId !== null ? (
          <div className="space-y-2">
            <p className={OPERATOR_TYPOGRAPHY.body}>
              Loaded snapshot <code className="break-all">{snapshotId}</code>
            </p>
            <Button type="button" variant="outline" onClick={() => setSnapshotFormExpanded(true)}>
              Change snapshot
            </Button>
          </div>
        ) : (
          <form onSubmit={submit} className="space-y-2">
            <Label htmlFor="public-ip-snapshot-id">Snapshot ID</Label>
            <div className="flex flex-wrap items-center gap-2">
              <Input
                id="public-ip-snapshot-id"
                className="max-w-sm"
                value={draft}
                onChange={(event) => setDraft(event.target.value)}
                autoComplete="off"
                spellCheck={false}
                aria-describedby="public-ip-snapshot-hint"
                aria-invalid={draft.length > 0 && validDraft === null}
                required
              />
              <Button type="submit" variant="primary" disabled={validDraft === null || assessment.isFetching}>
                Load assessment
              </Button>
            </div>
            <p id="public-ip-snapshot-hint" className={OPERATOR_TYPOGRAPHY.helper}>
              {draft.length > 0 && validDraft === null
                ? "Enter a valid snapshot ID in UUID format."
                : "Use an existing Azure inventory snapshot ID from this workspace and project."}
            </p>
          </form>
        )}
        {snapshotId === null ? (
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="public-ip-assessment-awaiting-snapshot">
            {PUBLIC_IP_ASSESSMENT_AWAITING_SNAPSHOT_LINE}
          </p>
        ) : null}
        {snapshotId !== null && assessment.isPending ? (
          <p role="status" className={OPERATOR_TYPOGRAPHY.body}>Loading public IP assessment…</p>
        ) : null}
        {assessment.isError ? (
          <div className="space-y-2">
            <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="public-ip-assessment-load-failure-not-empty-capture">
              {PUBLIC_IP_ASSESSMENT_LOAD_FAILURE_NOT_EMPTY_CAPTURE_LINE}
            </p>
            <p role="alert" className={OPERATOR_TYPOGRAPHY.body}>{describeLoadError(assessment.error)}</p>
            <Button type="button" variant="outline" onClick={() => void assessment.refetch()} disabled={assessment.isFetching}>
              Retry assessment
            </Button>
          </div>
        ) : assessment.data !== undefined ? (
          <PublicIpAssessmentResults
            assessment={assessment.data}
            diagramControls={diagramEnabled ? (
              <>
                <FreeArchitectureDiagramView key={`viewer:${assessment.data.snapshotId}`} snapshotId={assessment.data.snapshotId} scopeKey={scopeKey} hasCaptureGaps={assessment.data.hasCaptureGaps} />
                <FreeArchitectureDiagramDownload key={`download:${assessment.data.snapshotId}`} snapshotId={assessment.data.snapshotId} />
              </>
            ) : undefined}
          />
        ) : null}
        {snapshotId !== null ? (
          <PublicIpAssessmentPagination
            assessment={assessment.isError ? undefined : assessment.data}
            page={page}
            onPageChange={setPage}
          />
        ) : null}
      </div>
    </OperatorPageContainer>
  );
}

export function PublicIpAssessmentClient({
  initialSnapshotId, diagramEnabled = false,
}: { readonly initialSnapshotId: string; readonly diagramEnabled?: boolean }) {
  const { productLine } = useProductLine();
  const scopeKey = useOperatorScopeQueryKey();

  if (productLine !== "security") {
    return null;
  }

  // Remount selection and pagination across operator scopes. The API remains
  // authoritative for the effective scope, reader identity and rollout grant.
  return (
    <ScopedAssessment
      key={JSON.stringify([scopeKey, initialSnapshotId])}
      initialSnapshotId={initialSnapshotId}
      scopeKey={scopeKey}
      diagramEnabled={diagramEnabled}
    />
  );
}
