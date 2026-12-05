"use client";

import { useEffect, useRef, useState } from "react";

import { Button } from "@/components/ui/button";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens-shell-typography";
import { proxyJsonGet } from "@/lib/proxy-json-client";

const PATH = "/api/proxy/v1/infra-evidence/remediation-factory/summary?view=reviewed-portfolio";

export function ReviewedPortfolioReportPanel() {
  const scope = useOperatorScopeQueryKey();
  if (!scope.tenantId || !scope.workspaceId || !scope.projectId) return null;

  return <ScopedReport key={JSON.stringify(scope)} />;
}

function ScopedReport() {
  const active = useRef<AbortController | null>(null);
  const [state, setState] = useState<"idle" | "pending" | "unavailable" | "failed" | "available">("idle");
  const [html, setHtml] = useState<string | null>(null);

  useEffect(() => () => active.current?.abort(), []);

  async function read() {
    active.current?.abort();
    const request = new AbortController();
    active.current = request;
    setHtml(null);
    setState("pending");
    try {
      const response = await proxyJsonGet<{ reportHtml?: unknown }>(PATH, { signal: request.signal, cache: "no-store" });
      if (request.signal.aborted) return;
      if (typeof response?.reportHtml === "string" && response.reportHtml.length > 0) {
        setHtml(response.reportHtml);
        setState("available");
      } else {
        setState("unavailable");
      }
    } catch {
      if (!request.signal.aborted) setState("failed");
    }
  }

  return (
    <section aria-labelledby="reviewed-portfolio-heading" className="space-y-2">
      <h2 id="reviewed-portfolio-heading" className={OPERATOR_TYPOGRAPHY.sectionTitle}>Reviewed portfolio comparison</h2>
      <p className={OPERATOR_TYPOGRAPHY.helper}>Compare reviewed disruption bounds and see what still needs evidence. This report cannot authorize changes.</p>
      <Button type="button" variant="outline" disabled={state === "pending"} onClick={() => void read()}>
        {state === "available" ? "Refresh portfolio report" : "Load portfolio report"}
      </Button>
      <div role="status">
        {state === "pending" ? "Checking for a current reviewed portfolio…" : null}
        {state === "unavailable" ? "No current reviewed portfolio is available for this project." : null}
        {state === "failed" ? "The portfolio report could not be loaded. Try again." : null}
      </div>
      {html !== null ? <iframe title="Advisory portfolio report" sandbox="" srcDoc={html} className="min-h-96 w-full rounded border bg-white" /> : null}
    </section>
  );
}
