"use client";

import { useEffect, useRef, useState } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { triggerBrowserBlobDownload } from "@/lib/api/downloads-blob-trigger-browser";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  fetchAssessmentCorrectionStatus,
  isAssessmentCorrectionDescriptorSha256,
  isAssessmentCorrectionGuid,
} from "@/lib/historical-revalidation/assessment-correction-status-api";
import { assessmentCorrectionDisplayStateLabel } from "@/lib/historical-revalidation/assessment-correction-status-labels";
import { formatAssessmentCorrectionStatusExport } from "@/lib/historical-revalidation/format-assessment-correction-status";
import type { AssessmentCorrectionStatusView } from "@/lib/historical-revalidation/assessment-correction-status-types";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { cn } from "@/lib/utils";

type LoadState = "idle" | "pending" | "failed" | "ready";

/** FND-110 — read-only original versus corrected status; does not append supersession rows or send notices. */
export function AssessmentCorrectionStatusPanel() {
  const scope = useOperatorScopeQueryKey();

  if (!scope.tenantId || !scope.workspaceId || !scope.projectId) {
    return null;
  }

  return <ScopedAssessmentCorrectionStatusPanel scopeKey={JSON.stringify(scope)} />;
}

function ScopedAssessmentCorrectionStatusPanel(props: { readonly scopeKey: string }) {
  const active = useRef<AbortController | null>(null);
  const [originalAssessmentId, setOriginalAssessmentId] = useState("");
  const [descriptorSha256, setDescriptorSha256] = useState("");
  const [loadState, setLoadState] = useState<LoadState>("idle");
  const [view, setView] = useState<AssessmentCorrectionStatusView | null>(null);
  const [pinnedDescriptor, setPinnedDescriptor] = useState("");

  useEffect(() => {
    active.current?.abort();
    setLoadState("idle");
    setView(null);
    setPinnedDescriptor("");
  }, [props.scopeKey]);

  useEffect(() => () => active.current?.abort(), []);

  const trimmedId = originalAssessmentId.trim();
  const trimmedDescriptor = descriptorSha256.trim().toLowerCase();
  const canSubmit =
    isAssessmentCorrectionGuid(trimmedId) && isAssessmentCorrectionDescriptorSha256(trimmedDescriptor);

  async function loadStatus() {
    if (!canSubmit) {
      return;
    }

    active.current?.abort();
    const request = new AbortController();
    active.current = request;
    setLoadState("pending");
    setView(null);

    try {
      const next = await fetchAssessmentCorrectionStatus({
        originalAssessmentId: trimmedId,
        originalDescriptorSha256: trimmedDescriptor,
        signal: request.signal,
      });

      if (request.signal.aborted) {
        return;
      }

      setView(next);
      setPinnedDescriptor(trimmedDescriptor);
      setLoadState("ready");
    } catch {
      if (!request.signal.aborted) {
        setLoadState("failed");
      }
    }
  }

  function downloadExport() {
    if (view === null || pinnedDescriptor.length === 0) {
      return;
    }

    void triggerBrowserBlobDownload(
      new Blob([formatAssessmentCorrectionStatusExport(pinnedDescriptor, view)], {
        type: "text/plain;charset=utf-8",
      }),
      "assessment-correction-status.txt",
    ).catch((error) => {
      console.error("Failed to download assessment correction status export", error);
    });
  }

  const helperClass = cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body);

  return (
    <section
      aria-labelledby="assessment-correction-status-heading"
      className="space-y-3 rounded-md border border-al-border p-3 dark:border-neutral-700"
    >
      <div className="space-y-1">
        <h2 id="assessment-correction-status-heading" className={OPERATOR_TYPOGRAPHY.sectionTitle}>
          Assessment correction status
        </h2>
        <p className={helperClass}>
          Read original versus corrected assessment disposition for a sealed descriptor pin. Investigation pending is not confirmed invalidity.
          This panel does not send customer notices.
        </p>
      </div>
      <div className="grid gap-3 md:grid-cols-2">
        <div>
          <Label htmlFor="assessment-correction-original-id">Original assessment ID</Label>
          <Input
            id="assessment-correction-original-id"
            value={originalAssessmentId}
            onChange={(event) => setOriginalAssessmentId(event.target.value)}
            autoComplete="off"
            spellCheck={false}
          />
        </div>
        <div>
          <Label htmlFor="assessment-correction-descriptor">Original descriptor SHA-256</Label>
          <Input
            id="assessment-correction-descriptor"
            value={descriptorSha256}
            onChange={(event) => setDescriptorSha256(event.target.value)}
            autoComplete="off"
            spellCheck={false}
          />
        </div>
      </div>
      <div className="flex flex-wrap gap-2">
        <Button type="button" variant="outline" disabled={!canSubmit || loadState === "pending"} onClick={() => void loadStatus()}>
          {loadState === "ready" ? "Refresh correction status" : "Load correction status"}
        </Button>
        {view !== null ? (
          <Button type="button" variant="outline" size="sm" onClick={downloadExport}>
            Download status export
          </Button>
        ) : null}
      </div>
      <div role="status" className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        {loadState === "pending" ? "Loading correction status for the pinned assessment…" : null}
        {loadState === "failed" ? "Correction status could not be loaded. Check the IDs and try again." : null}
      </div>
      {view !== null ? (
        <aside aria-label="Assessment correction status result" className="space-y-2" data-testid="assessment-correction-status-result">
          <p className={helperClass}>{assessmentCorrectionDisplayStateLabel(view.state)}</p>
          {view.authoritativeAssessmentId !== null ? (
            <p className={helperClass}>
              Authoritative reference: <code className="break-all">{view.authoritativeAssessmentId}</code>
            </p>
          ) : null}
          {view.history.length > 0 ? (
            <ul className="m-0 list-disc space-y-1 pl-4">
              {view.history.map((row) => (
                <li key={row.supersessionId} className={OPERATOR_TYPOGRAPHY.body}>
                  {row.recordedAtUtc}: {row.investigationState} → corrected{" "}
                  <code className="break-all">{row.correctedAssessmentId}</code>
                </li>
              ))}
            </ul>
          ) : (
            <p className={helperClass}>No supersession rows are recorded for this descriptor pin.</p>
          )}
        </aside>
      ) : null}
    </section>
  );
}