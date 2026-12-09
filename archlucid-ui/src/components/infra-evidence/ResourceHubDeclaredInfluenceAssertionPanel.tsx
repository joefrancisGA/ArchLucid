"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { Loader2 } from "lucide-react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { StatusTag } from "@/components/ui/status-tag";
import { Textarea } from "@/components/ui/textarea";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { formatIsoUtcForDisplay } from "@/lib/format-iso-utc";
import { isExpirationUtcInFuture } from "@/lib/governance/declared-connections-status";
import { formatAiDeclaredInfluenceEvidenceReference, tryParseAiDeclaredInfluenceEvidenceReference } from "@/lib/product-line/ai-declared-influence-evidence-reference";
import {
  createSecurityAssetAssertion,
  listSecurityAssetAssertions,
  renewSecurityAssetAssertion,
  revokeSecurityAssetAssertion,
} from "@/lib/security-asset-assertion-api";
import type { SecurityAssetAssertionRow } from "@/lib/security-asset-assertion-types";
import { showError, showSuccess } from "@/lib/toast";
import { cn } from "@/lib/utils";

const MINIMUM_RATIONALE_LENGTH = 20;

function defaultExpirationIso(): string {
  const date = new Date();
  date.setUTCDate(date.getUTCDate() + 90);

  return date.toISOString();
}

function isDeclaredInfluenceAssertion(row: SecurityAssetAssertionRow): boolean {
  return tryParseAiDeclaredInfluenceEvidenceReference(row.evidenceReference) != null;
}

export type ResourceHubDeclaredInfluenceAssertionPanelProps = {
  readonly cloudResourceId: string;
  readonly disabled?: boolean;
};

export function ResourceHubDeclaredInfluenceAssertionPanel(
  props: ResourceHubDeclaredInfluenceAssertionPanelProps,
) {
  const [rows, setRows] = useState<SecurityAssetAssertionRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [revokingAssertionId, setRevokingAssertionId] = useState<string | null>(null);
  const [renewingAssertionId, setRenewingAssertionId] = useState<string | null>(null);

  const [sourceLabel, setSourceLabel] = useState("");
  const [rationale, setRationale] = useState("");
  const [expirationUtc, setExpirationUtc] = useState(defaultExpirationIso);
  const [approvedByActorKey, setApprovedByActorKey] = useState("");

  const expirationFuture = isExpirationUtcInFuture(expirationUtc);
  const expirationError =
    expirationUtc.trim().length > 0 && !expirationFuture ? "Expiration must be a future UTC instant." : null;

  const canSubmit = useMemo(() => {
    return (
      sourceLabel.trim().length > 0
      && rationale.trim().length >= MINIMUM_RATIONALE_LENGTH
      && approvedByActorKey.trim().length > 0
      && expirationUtc.trim().length > 0
      && expirationFuture
      && props.disabled !== true
    );
  }, [
    approvedByActorKey,
    expirationFuture,
    expirationUtc,
    props.disabled,
    rationale,
    sourceLabel,
  ]);

  const influenceRows = useMemo(
    () => rows.filter((row) => row.cloudResourceId.trim() === props.cloudResourceId.trim() && isDeclaredInfluenceAssertion(row)),
    [props.cloudResourceId, rows],
  );

  const loadRows = useCallback(async () => {
    setLoadError(null);
    setLoading(true);

    try {
      const nextRows = await listSecurityAssetAssertions();
      setRows(nextRows);
    } catch (error) {
      setRows([]);
      setLoadError(error instanceof Error ? error.message : "Could not load asset assertions.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadRows();
  }, [loadRows]);

  async function handleCreate(): Promise<void> {
    if (!canSubmit || submitting) {
      return;
    }

    setSubmitting(true);

    try {
      await createSecurityAssetAssertion({
        cloudResourceId: props.cloudResourceId.trim(),
        dataSensitivity: "Internal",
        regulatoryClass: "None",
        deploymentEnvironment: "NonProduction",
        businessCriticality: "Medium",
        isRevenueImpact: false,
        isPatientImpact: false,
        rationale: rationale.trim(),
        evidenceReference: formatAiDeclaredInfluenceEvidenceReference(sourceLabel),
        expirationUtc,
        approvedByActorKey: approvedByActorKey.trim(),
      });
      showSuccess("Declared influence assertion saved.");
      setSourceLabel("");
      setRationale("");
      await loadRows();
    } catch (error) {
      showError(error instanceof Error ? error.message : "Could not save declared influence assertion.");
    } finally {
      setSubmitting(false);
    }
  }

  async function handleRenew(assertionId: string): Promise<void> {
    if (renewingAssertionId != null || revokingAssertionId != null) {
      return;
    }

    if (approvedByActorKey.trim().length === 0) {
      showError("Enter an approver actor key before renewing.");

      return;
    }

    if (!expirationFuture) {
      showError("Set a future expiration (UTC ISO) before renewing.");

      return;
    }

    setRenewingAssertionId(assertionId);

    try {
      await renewSecurityAssetAssertion(assertionId, {
        expirationUtc,
        approvedByActorKey: approvedByActorKey.trim(),
      });
      showSuccess("Declared influence assertion renewed.");
      await loadRows();
    } catch (error) {
      showError(error instanceof Error ? error.message : "Could not renew assertion.");
    } finally {
      setRenewingAssertionId(null);
    }
  }

  async function handleRevoke(assertionId: string): Promise<void> {
    if (revokingAssertionId != null || renewingAssertionId != null || approvedByActorKey.trim().length === 0) {
      if (approvedByActorKey.trim().length === 0) {
        showError("Enter an approver actor key before revoking.");
      }

      return;
    }

    setRevokingAssertionId(assertionId);

    try {
      await revokeSecurityAssetAssertion(assertionId, approvedByActorKey.trim());
      showSuccess("Declared influence assertion revoked.");
      await loadRows();
    } catch (error) {
      showError(error instanceof Error ? error.message : "Could not revoke assertion.");
    } finally {
      setRevokingAssertionId(null);
    }
  }

  return (
    <section className="rounded-lg border border-border bg-card p-4 shadow-sm" data-testid="resource-hub-declared-influence-panel">
      <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Declared untrusted influence</h2>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
        Record human assertions that an external corpus may influence this AI workload. Analysis materializes
        {" "}
        <code className="text-sm">INFLUENCED_BY</code>
        {" "}
        edges from active assertions only.
      </p>
      <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
        Assertions decay at expiration; privilege-path ranking picks up declared influence exposure on the next analysis run.
        Renew an active row with the expiration and approver fields below.
      </p>

      {loading ? (
        <p className={cn("m-0 mt-3 inline-flex items-center gap-2", OPERATOR_TYPOGRAPHY.helper)} data-testid="resource-hub-declared-influence-loading">
          <Loader2 className="size-4 animate-spin" aria-hidden />
          Loading assertions…
        </p>
      ) : null}

      {!loading && loadError != null ? (
        <p className={cn("m-0 mt-3 text-destructive", OPERATOR_TYPOGRAPHY.helper)} data-testid="resource-hub-declared-influence-load-error">
          {loadError}
        </p>
      ) : null}

      {!loading && loadError == null && influenceRows.length > 0 ? (
        <ul className="m-0 mt-3 list-none space-y-2 p-0">
          {influenceRows.map((row) => {
            const label = tryParseAiDeclaredInfluenceEvidenceReference(row.evidenceReference) ?? "Unknown source";

            return (
              <li
                key={row.assertionId}
                className="flex flex-wrap items-center justify-between gap-2 rounded-md border border-border/60 px-3 py-2"
                data-testid={`resource-hub-declared-influence-row-${row.assertionId}`}
              >
                <span className={OPERATOR_TYPOGRAPHY.body}>
                  {label}
                  {" "}
                  <StatusTag kind="neutral" label={row.status ?? "Unknown"} />
                  <span className={cn("ml-2", OPERATOR_TYPOGRAPHY.helper)}>
                    Expires
                    {" "}
                    {formatIsoUtcForDisplay(row.expirationUtc)}
                  </span>
                </span>
                {row.status === "Active" ? (
                  <span className="inline-flex flex-wrap gap-2">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      disabled={
                        renewingAssertionId === row.assertionId
                        || revokingAssertionId === row.assertionId
                        || props.disabled === true
                      }
                      onClick={() => void handleRenew(row.assertionId)}
                      data-testid={`resource-hub-declared-influence-renew-${row.assertionId}`}
                    >
                      Renew
                    </Button>
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      disabled={
                        renewingAssertionId === row.assertionId
                        || revokingAssertionId === row.assertionId
                        || props.disabled === true
                      }
                      onClick={() => void handleRevoke(row.assertionId)}
                      data-testid={`resource-hub-declared-influence-revoke-${row.assertionId}`}
                    >
                      Revoke
                    </Button>
                  </span>
                ) : null}
              </li>
            );
          })}
        </ul>
      ) : null}

      <div className="mt-4 space-y-3">
        <div className="space-y-1">
          <Label htmlFor="declared-influence-source-label">External source label</Label>
          <Input
            id="declared-influence-source-label"
            value={sourceLabel}
            disabled={props.disabled === true}
            onChange={(event) => setSourceLabel(event.target.value)}
            placeholder="Public web corpus"
            data-testid="resource-hub-declared-influence-source-label"
          />
        </div>
        <div className="space-y-1">
          <Label htmlFor="declared-influence-rationale">Rationale</Label>
          <Textarea
            id="declared-influence-rationale"
            value={rationale}
            disabled={props.disabled === true}
            onChange={(event) => setRationale(event.target.value)}
            rows={3}
            data-testid="resource-hub-declared-influence-rationale"
          />
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
            {rationale.trim().length}
            /
            {MINIMUM_RATIONALE_LENGTH}
            {" "}
            characters minimum
          </p>
        </div>
        <div className="space-y-1">
          <Label htmlFor="declared-influence-expiration">Expiration (UTC ISO)</Label>
          <Input
            id="declared-influence-expiration"
            value={expirationUtc}
            disabled={props.disabled === true}
            onChange={(event) => setExpirationUtc(event.target.value)}
            data-testid="resource-hub-declared-influence-expiration"
          />
          {expirationError != null ? (
            <p className={cn("m-0 text-destructive", OPERATOR_TYPOGRAPHY.helper)}>{expirationError}</p>
          ) : null}
        </div>
        <div className="space-y-1">
          <Label htmlFor="declared-influence-approver">Approver actor key</Label>
          <Input
            id="declared-influence-approver"
            value={approvedByActorKey}
            disabled={props.disabled === true}
            onChange={(event) => setApprovedByActorKey(event.target.value)}
            data-testid="resource-hub-declared-influence-approver"
          />
        </div>
        <Button
          type="button"
          disabled={!canSubmit || submitting}
          onClick={() => void handleCreate()}
          data-testid="resource-hub-declared-influence-save"
        >
          {submitting ? (
            <>
              <Loader2 className="mr-2 size-4 animate-spin" aria-hidden />
              Saving…
            </>
          ) : (
            "Save declared influence"
          )}
        </Button>
      </div>
    </section>
  );
}