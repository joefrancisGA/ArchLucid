"use client";

import { useEffect, useState, type ReactNode } from "react";

import { OperatorShellAccessGateLoading } from "@/components/operator/OperatorShellAccessGateLoading";
import { operatorHomeGateAllowsInitialPaint } from "@/lib/operator/operator-shell-access-gate";

/**
 * Defers operator home paint until client auth state is known. Unsigned JWT visitors stay on
 * the app host; `useOperatorShellAccessRedirects` sends them to `/auth/signin` instead of
 * the marketing welcome page.
 */
export function OperatorHomeGate({ children }: { children: ReactNode }) {
  const [allow, setAllow] = useState(operatorHomeGateAllowsInitialPaint);

  useEffect(() => {
    setAllow(operatorHomeGateAllowsInitialPaint());
  }, []);

  if (!allow) {
    return <OperatorShellAccessGateLoading />;
  }

  return <>{children}</>;
}
