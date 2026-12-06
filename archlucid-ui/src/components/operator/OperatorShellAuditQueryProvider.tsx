"use client";

import { createContext, Suspense, useContext, useLayoutEffect, useState, type ReactNode } from "react";
import { useSearchParams } from "next/navigation";

const AuditQueryRunId = createContext<string | null>(null);

function AuditQueryRunIdObserver({ onChange }: { readonly onChange: (runId: string | null) => void }) {
  const runId = useSearchParams()?.get("runId") ?? null;
  useLayoutEffect(() => onChange(runId), [onChange, runId]);
  return null;
}

/** Observe same-path query updates without putting the operator shell behind a search-param boundary. */
export function OperatorShellAuditQueryProvider({ children }: { readonly children: ReactNode }) {
  const [runId, setRunId] = useState<string | null>(null);

  return (
    <AuditQueryRunId.Provider value={runId}>
      <Suspense fallback={null}>
        <AuditQueryRunIdObserver onChange={setRunId} />
      </Suspense>
      {children}
    </AuditQueryRunId.Provider>
  );
}

export function useOperatorShellAuditQueryRunId(): string | null {
  return useContext(AuditQueryRunId);
}
