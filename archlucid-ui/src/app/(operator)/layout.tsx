import type { ReactNode } from "react";

import { WorkspaceModeProvider } from "@/components/WorkspaceModeProvider";
import { WorkingCareerRehearsalIntentProvider } from "@/components/governance/WorkingCareerRehearsalIntentProvider";
import { OperatorQueryProvider } from "@/components/operator/OperatorQueryProvider";
import { SampleReviewsOnOverviewPreferenceProvider } from "@/components/SampleReviewsOnOverviewPreferenceProvider";
import { WhereToGoNextPreferenceProvider } from "@/components/WhereToGoNextPreferenceProvider";
import { OperatorLayoutClient } from "./OperatorLayoutClient";

/**
 * Keep operator-only preferences inside the operator route group, not the root
 * layout: public marketing pages must not hydrate account preference clients.
 * Provider order is preserved for all operator routes.
 */
export default function OperatorLayout({ children }: { children: ReactNode }) {
  return (
    <WorkspaceModeProvider>
      <WorkingCareerRehearsalIntentProvider>
        <OperatorQueryProvider>
          <WhereToGoNextPreferenceProvider>
            <SampleReviewsOnOverviewPreferenceProvider>
              <OperatorLayoutClient>{children}</OperatorLayoutClient>
            </SampleReviewsOnOverviewPreferenceProvider>
          </WhereToGoNextPreferenceProvider>
        </OperatorQueryProvider>
      </WorkingCareerRehearsalIntentProvider>
    </WorkspaceModeProvider>
  );
}
