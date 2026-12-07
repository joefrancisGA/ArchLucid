"use client";

import { CorePilotReviewStatusUnavailable } from "@/components/CorePilotReviewStatusUnavailable";
import { OperatorFirstRunWorkflowPanel } from "@/components/operator/OperatorFirstRunWorkflowPanel";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import { SamplePackageShortcutsCard } from "@/components/operator-home/SamplePackageShortcutsCard";
import { useCorePilotCommitContextQuery } from "@/hooks/use-core-pilot-commit-context-query";
import type { CorePilotCommitContext } from "@/lib/core-pilot-commit-context";
import { useArchitectWorkspaceChrome } from "@/hooks/useArchitectWorkspaceChrome";
import {
  isBuyerPolishedOperatorShellEnv,
  isBuyerSafeDemoMarketingChromeEnv,
  isOperatorExperienceFullShellEnv,
} from "@/lib/demo-ui-env";

const emptyCommitContext: CorePilotCommitContext = {
  hasCommittedManifest: false,
  committedReviewCount: 0,
  latestRunId: null,
  firstCommittedRunId: null,
  secondCommittedRunId: null,
  latestRunReadyToFinalize: false,
  sealedReviewRecord: null,
};

/**
 * Wraps {@link OperatorFirstRunWorkflowPanel}: in buyer-safe demo builds, the right rail elevates reviewing the
 * completed Claims Intake spine over pure first-run language. Hidden entirely in buyer-polished operator shell
 * to reduce CTA noise — the sample review card on the main column is sufficient.
 *
 * {@link SamplePackageShortcutsCard} renders immediately on the curated rail (no commit-context probe).
 */
export function HomeFirstRunWorkflowGate() {
  const exploreCompletedOutput = isBuyerSafeDemoMarketingChromeEnv();
  const architectWorkspaceChrome = useArchitectWorkspaceChrome();
  const curatedShortcutsRail = !isOperatorExperienceFullShellEnv() && !architectWorkspaceChrome;
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv() && !architectWorkspaceChrome;
  const needsCommitProbe = !exploreCompletedOutput && !curatedShortcutsRail && !buyerPolishedShell;

  const commitContextQuery = useCorePilotCommitContextQuery({ enabled: needsCommitProbe });

  const commitCtx: CorePilotCommitContext | null = (() => {
    if (exploreCompletedOutput) {
      return { ...emptyCommitContext, hasCommittedManifest: true };
    }

    if (!needsCommitProbe) {
      return emptyCommitContext;
    }

    if (commitContextQuery.isPending) {
      return null;
    }

    return commitContextQuery.data ?? emptyCommitContext;
  })();

  if (buyerPolishedShell) {
    return null;
  }

  if (curatedShortcutsRail) {
    return <SamplePackageShortcutsCard />;
  }

  if (needsCommitProbe && commitContextQuery.isError) {
    return (
      <div data-testid="home-first-run-commit-probe-error">
        <CorePilotReviewStatusUnavailable />
      </div>
    );
  }

  if (commitCtx === null) {
    return (
      <div
        className={cn("min-h-[100px] w-full text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="home-first-run-commit-probe-loading"
        role="status"
        aria-busy="true"
      >
        Loading first-run guidance…
      </div>
    );
  }

  if (commitCtx.hasCommittedManifest && !exploreCompletedOutput) {
    return null;
  }

  return <OperatorFirstRunWorkflowPanel exploreCompletedOutput={exploreCompletedOutput} />;
}
