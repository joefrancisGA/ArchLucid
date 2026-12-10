"use client";

import { useSecureNowHomeWorkspaceStatus } from "@/hooks/use-securenow-home-workspace-status";
import { isSecureNowHomeWorkSummaryWithheld } from "@/lib/product-line/securenow-home-workspace-status";

import { SecureNowHomeEnvironmentContext } from "./SecureNowHomeEnvironmentContext";
import { SecureNowHomeWorkSummary } from "./SecureNowHomeWorkSummary";

/** SecureNow `/` home — environment line and counted work links when collection status is trustworthy. */
export function SecureNowHomeEvidencePanels(): React.JSX.Element | null {
  const { phase } = useSecureNowHomeWorkspaceStatus();

  if (isSecureNowHomeWorkSummaryWithheld(phase)) {
    return null;
  }

  return (
    <>
      <SecureNowHomeEnvironmentContext />
      <SecureNowHomeWorkSummary />
    </>
  );
}