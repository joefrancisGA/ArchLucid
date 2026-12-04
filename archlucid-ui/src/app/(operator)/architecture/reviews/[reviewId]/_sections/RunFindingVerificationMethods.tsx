"use client";

import { useEffect, useRef, useState, type FormEvent } from "react";

import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import type { components } from "@/lib/api-types/schemas.generated";
import { apiGet } from "@/lib/api/http";
import type { OperatorScopeQueryKey } from "@/lib/operator/operator-scope-query-key";

type VerificationReport = components["schemas"]["FindingVerificationReportResponse"];
type VerificationResult = components["schemas"]["FindingVerificationResultResponse"];

const uuid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
const sameId = (left: string, right: string) => left.toLowerCase() === right.toLowerCase();

function methodLabel(result: VerificationResult, scope: OperatorScopeQueryKey): string {
  const proof = result.verificationProvenance;
  if (!proof || proof.schemaVersion !== 1 || proof.subjectKind !== "Finding"
    || !sameId(proof.subjectId, result.findingId)
    || !sameId(proof.tenantId, scope.tenantId)
    || !sameId(proof.workspaceId, scope.workspaceId)
    || !sameId(proof.projectId, scope.projectId)) {
    return "No bound verification method recorded";
  }

  switch (proof.method) {
    case "SelfCheck": return "Model self-check";
    case "IndependentModel":
      return proof.independence === "Independent"
        ? "Independent model check" : "Model check with independence unverified";
    case "DeterministicEvidence": return "Deterministic evidence check";
    case "HumanAdjudication": return "Human adjudication";
    default: return "No bound verification method recorded";
  }
}

export function RunFindingVerificationMethods({ runId }: { readonly runId: string }) {
  const scope = useOperatorScopeQueryKey();
  if (![runId, scope.tenantId, scope.workspaceId, scope.projectId].every((value) => uuid.test(value))) {
    return null;
  }

  return <VerificationMethods key={`${runId}:${scope.tenantId}:${scope.workspaceId}:${scope.projectId}`}
    runId={runId} scope={scope} />;
}

function VerificationMethods({ runId, scope }: {
  readonly runId: string;
  readonly scope: OperatorScopeQueryKey;
}) {
  const [reportId, setReportId] = useState("");
  const [report, setReport] = useState<VerificationReport | null>(null);
  const [state, setState] = useState<"idle" | "loading" | "error">("idle");
  const request = useRef<AbortController | null>(null);

  useEffect(() => () => request.current?.abort(), []);

  async function loadReport(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const id = reportId.trim();
    if (!uuid.test(id)) return;

    request.current?.abort();
    const controller = new AbortController();
    request.current = controller;
    setReport(null);
    setState("loading");
    try {
      const value = await apiGet<VerificationReport>(
        `/v1/runs/${encodeURIComponent(runId)}/finding-verification/${encodeURIComponent(id)}`,
        { signal: controller.signal },
      );
      if (controller.signal.aborted) return;
      if (!sameId(value.runId, runId) || !sameId(value.reportId, id) || !Array.isArray(value.results)) {
        setState("error");
        return;
      }
      setReport(value);
      setState("idle");
    } catch {
      if (!controller.signal.aborted) setState("error");
    }
  }

  return (
    <details className="space-y-2 rounded border p-3 text-sm">
      <summary className="cursor-pointer font-medium">Recorded finding verification methods</summary>
      <p>These are historical checks. They do not change the finding’s disposition.</p>
      <form onSubmit={loadReport} className="flex flex-wrap items-end gap-2">
        <label className="grid gap-1">
          Verification report ID
          <input className="rounded border px-2 py-1" value={reportId} onChange={(event) => setReportId(event.target.value)} />
        </label>
        <button type="submit" className="rounded border px-3 py-1" disabled={!uuid.test(reportId.trim()) || state === "loading"}>
          Load recorded methods
        </button>
      </form>
      {state !== "idle" ? <p role="status">
        {state === "loading" ? "Loading the verification report…" : "The verification report could not be loaded for this review."}
      </p> : null}
      {report ? (
        <>
          <p>Report {report.reportId}</p>
          {report.results.length === 0 ? <p>No finding results are recorded in this report.</p> : (
            <ul className="space-y-1">
              {report.results.map((result, index) => (
                <li key={`${result.findingId}:${index}`}>
                  {result.findingId} — {methodLabel(result, scope)}
                </li>
              ))}
            </ul>
          )}
        </>
      ) : null}
    </details>
  );
}
