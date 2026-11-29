"use client";

import dynamic from "next/dynamic";
import { useEffect, useId, useRef, useState, type FormEvent } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { StatusTag } from "@/components/ui/status-tag";
import { apiGet } from "@/lib/api-client";
import { downloadBrowserTextFile } from "@/lib/graph-view-model-export";
import type { components } from "@/lib/openapi-schemas";

const CoverageDiagram = dynamic(
  () => import("@/components/help/MermaidDiagram").then((module) => module.MermaidDiagram),
  { ssr: false },
);

type Result = components["schemas"]["OperationalDependencyCoverageResponse"];
type Assessment = NonNullable<Result["assessment"]>;

type Props = { source: "architecture" | "inventory"; sourceId: string };

const CLASS_LABELS: Record<string, string> = {
  Service: "Service", NetworkAttachment: "Network attachment", PrivateEndpointTarget: "Private endpoint",
  DnsConfiguration: "DNS", Identity: "Identity", Data: "Data", ExternalIntegration: "External integration",
};

const REASONS: Record<string, string> = {
  "capture-reported-gaps": "The source capture reported gaps.",
  "capture-reported-insufficient-permissions": "The capture reported insufficient permissions.",
  "capture-contains-unsupported-resource-types": "The capture includes unsupported resource types.",
  "source-capability-not-established": "The source's capability to observe this dependency class is not established.",
  "no-permission-and-environment-verified-check-for-window": "No authorized check covered this dependency class, environment and observation window.",
  "no-fresh-source-within-window": "No source was fresh for this observation window.",
  "no-relationship-was-observed-not-proof-of-absence": "No relationship was observed. That does not establish absence.",
  "no-fresh-attributed-relationship": "No fresh, attributed relationship was recorded.",
  "unobserved-external-dependencies-may-exist": "External dependencies may be outside the capture.",
  "contradictory-observations": "Scoped checks and relationship evidence disagree.",
  "recorded-observation-not-class-completeness": "The source recorded this relationship. That does not establish coverage of the whole class.",
  "outside-window-or-past-source-freshness-limit": "The source is outside the requested window or past its freshness limit.",
  "source-observation-time-unavailable": "The source did not record an observation time.",
  "not-an-independent-observation": "The source is an inference or assertion, not an independent observation.",
  "conflicts-with-an-independent-scoped-check": "This relationship conflicts with an independent scoped check.",
  "source-relationship-provenance-not-established": "The source relationship has no established provenance.",
};

const STATUS_LABELS: Record<string, string> = {
  verified: "Verified", inferred: "Inferred", stale: "Stale", unknown: "Unknown",
  partial: "Partial", conflicting: "Conflicting", "observed-within-scope": "Observed within scope",
  "no-dependency-observed": "No dependency observed within scope",
};

function CoverageStatus({ value = "unknown" }: { value?: string | null }) {
  const status = value ?? "unknown";
  return <StatusTag kind={status === "verified" ? "ready" : status === "conflicting" ? "needs-attention" : "neutral"}
    label={STATUS_LABELS[status] ?? "Unknown"} />;
}

export function OperationalDependencyCoveragePanel({ source, sourceId }: Props) {
  const form = useId();
  const active = useRef<AbortController | null>(null);
  const [catalog, setCatalog] = useState<Result | null>(null);
  const [assessment, setAssessment] = useState<Assessment | null>(null);
  const [serviceId, setServiceId] = useState("");
  const [environment, setEnvironment] = useState("");
  const [start, setStart] = useState("");
  const [end, setEnd] = useState("");
  const [busy, setBusy] = useState(false);
  const [diagramOpen, setDiagramOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const path = source === "architecture"
    ? `/v1/runs/${encodeURIComponent(sourceId)}/operational-dependency-coverage`
    : `/v1/infra-evidence/snapshots/${encodeURIComponent(sourceId)}/operational-dependency-coverage`;

  useEffect(() => () => active.current?.abort(), []);

  async function load(query?: URLSearchParams) {
    active.current?.abort();
    const request = new AbortController();
    active.current = request;
    setBusy(true);
    setError(null);
    setAssessment(null);
    setDiagramOpen(false);
    try {
      const result = await apiGet<Result>(query ? `${path}?${query.toString()}` : path, { signal: request.signal });
      if (request.signal.aborted) return;
      if (query) {
        setAssessment(result.assessment ?? null);
        if (!result.assessment) setError("The source did not return an assessment for that selection.");
      } else {
        setCatalog(result);
        const now = new Date();
        setEnd(now.toISOString().slice(0, 10));
        setStart(new Date(now.getTime() - 6 * 86_400_000).toISOString().slice(0, 10));
      }
    } catch {
      if (!request.signal.aborted) setError("Dependency coverage is unavailable for this selection. Check the selected source and try again.");
    } finally {
      if (!request.signal.aborted) setBusy(false);
    }
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!serviceId || !environment.trim() || !start || !end || end < start) return;
    void load(new URLSearchParams({ serviceId, environment: environment.trim(),
      fromUtc: `${start}T00:00:00Z`, toUtc: `${end}T23:59:59.999Z` }));
  }

  return (
    <section className="space-y-4 rounded-md border border-neutral-200 p-4 dark:border-neutral-800" aria-labelledby={`${form}-heading`}>
      <h2 id={`${form}-heading`} className="text-base font-semibold">Operational dependency coverage</h2>
      <p className="text-sm text-al-text-secondary">See recorded relationships and what the evidence did not establish.</p>
      {catalog === null ? <Button variant="outline" type="button" onClick={() => void load()} disabled={busy}>
        Load dependency coverage
      </Button> : (
        <form className="flex flex-wrap items-end gap-3" onSubmit={submit}>
          <div className="space-y-1">
            <Label htmlFor={`${form}-service`}>Service or component</Label>
            <select className="block max-w-72 rounded border border-neutral-300 bg-transparent p-2 text-sm dark:border-neutral-700"
              id={`${form}-service`} value={serviceId} onChange={(event) => setServiceId(event.target.value)} required>
              <option value="">Choose a recorded service</option>
              {catalog.targets?.filter((target) => target.id).map((target) => (
                <option value={target.id} key={target.id}>{target.label || target.id}</option>
              ))}
            </select>
          </div>
          <div className="space-y-1"><Label htmlFor={`${form}-environment`}>Environment</Label>
            <Input id={`${form}-environment`} value={environment} maxLength={64} placeholder="For example, production"
              onChange={(event) => setEnvironment(event.target.value)} required />
          </div>
          <div className="space-y-1"><Label htmlFor={`${form}-start`}>From date (UTC)</Label>
            <Input id={`${form}-start`} type="date" value={start} onChange={(event) => setStart(event.target.value)} required />
          </div>
          <div className="space-y-1"><Label htmlFor={`${form}-end`}>Through date (UTC)</Label>
            <Input id={`${form}-end`} type="date" min={start || undefined} value={end} onChange={(event) => setEnd(event.target.value)} required />
          </div>
          <Button type="submit" disabled={busy || !serviceId || !environment.trim() || !start || !end || end < start}>Assess coverage</Button>
          {!catalog.targets?.length && <p className="w-full text-sm">This source did not record assessable dependency targets.</p>}
          {catalog.targetsTruncated && <p className="w-full text-sm">Only the first 500 recorded targets are listed.</p>}
        </form>
      )}
      {busy && <p role="status" className="text-sm">Loading dependency evidence…</p>}
      {error && <p role="alert" className="text-sm">{error}</p>}
      {assessment && (
        <div className="space-y-4">
          <p className="text-sm">{assessment.serviceLabel} · {assessment.environment} · {assessment.fromUtc} to {assessment.toUtc}</p>
          <ul className="space-y-2 text-sm" aria-label="Coverage by dependency class">
            {assessment.classes?.map((entry) => (
              <li key={entry.dependencyClass}>
                <details>
                  <summary>{CLASS_LABELS[entry.dependencyClass ?? ""] ?? entry.dependencyClass} <CoverageStatus value={entry.status} /></summary>
                  <ul className="ml-4 list-disc">
                    {entry.reasons?.map((reason) => <li key={reason}>{REASONS[reason] ?? reason}</li>)}
                    <li>{entry.readOnlyVerification}</li>
                    {entry.checks?.map((check) => <li key={`${check.snapshotId}/${check.recordId}`}>Check {check.recordId} · {check.snapshotId}</li>)}
                  </ul>
                </details>
              </li>
            ))}
          </ul>
          <details>
            <summary>Recorded relationships and source evidence</summary>
            {!assessment.relationships?.length && <p className="text-sm">No relationships were recorded in this view. This does not establish absence.</p>}
            <ul className="space-y-2 text-sm">
              {assessment.relationships?.map((edge, index) => {
                const evidence = edge.evidence;
                const pin = assessment.sources?.find((source) => source.snapshotId === evidence?.snapshotId);
                return (
                  <li key={`${evidence?.snapshotId}/${evidence?.recordId}/${index}`}>
                    <details>
                      <summary>{edge.dependentLabel} → {edge.dependencyLabel} <CoverageStatus value={edge.status} /></summary>
                      <p>{REASONS[edge.reason ?? ""] ?? edge.reason}</p>
                      <p>Source {pin?.source} · {pin?.version || "version not recorded"} · {pin?.recordedUtc || "time not recorded"}</p>
                      <p className="break-all">Snapshot {evidence?.snapshotId} · record {evidence?.recordId}</p>
                      <p>{evidence?.nativeRelationship} · {evidence?.provenance || "provenance not recorded"} · {evidence?.sourceRule}</p>
                    </details>
                  </li>
                );
              })}
            </ul>
            {assessment.relationshipsTruncated && <p className="text-sm">The relationship list is truncated.</p>}
          </details>
          <div className="flex flex-wrap gap-2">
            {assessment.diagramMermaid && <Button type="button" variant="outline" aria-expanded={diagramOpen}
              onClick={() => setDiagramOpen(!diagramOpen)}>{diagramOpen ? "Hide dependency diagram" : "Show dependency diagram"}</Button>}
            {assessment.reportMarkdown && <Button type="button" variant="outline" onClick={() => downloadBrowserTextFile(
              "operational-dependency-coverage.md", assessment.reportMarkdown ?? "", "text/markdown;charset=utf-8",
            )}>Download coverage report</Button>}
          </div>
          {diagramOpen && assessment.diagramMermaid && <CoverageDiagram source={assessment.diagramMermaid}
            accessibleName="Operational dependency coverage diagram" description="Recorded dependencies and coverage limits for the selected scope." />}
        </div>
      )}
    </section>
  );
}
