"use client";

import {
  ProvenanceSectionNav,
} from "@/components/provenance/ProvenanceSectionNav";
import { useGovernanceMode } from "@/hooks/use-governance-mode";
import { useProductionEvalChrome } from "@/hooks/useProductionDeskChrome";
import { buildRunDetailActivityTabSections } from "@/lib/runs/run-detail-activity-tab-section-nav";

export type RunDetailActivityTabSectionNavProps = {
  readonly hasManifestId?: boolean;
  readonly showAssessmentCorrectionStatus?: boolean;
  readonly showFailureDetails?: boolean;
  readonly placement: "inline-top" | "sidebar";
};

/** In-page anchor nav for the Activity tab on long review workspaces. */
export function RunDetailActivityTabSectionNav(
  props: RunDetailActivityTabSectionNavProps,
): React.JSX.Element | null {
  const { isGovernanceModeEnabled, vocabulary } = useGovernanceMode();
  const buyerPolishedArtifactTable = useProductionEvalChrome();
  const sections = buildRunDetailActivityTabSections({
    buyerPolishedArtifactTable,
    authorityChainLabel: isGovernanceModeEnabled ? vocabulary.authorityChainLabel : "",
    hasManifestId: props.hasManifestId,
    showAssessmentCorrectionStatus: props.showAssessmentCorrectionStatus,
    showFailureDetails: props.showFailureDetails,
  });

  return <ProvenanceSectionNav sections={sections} placement={props.placement} />;
}
