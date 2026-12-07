import type { ProvenanceSection } from "@/components/provenance/ProvenanceSectionNav";
import { RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID } from "@/lib/historical-revalidation/assessment-correction-status-run-detail";

export type BuildRunDetailActivityTabSectionsArgs = {
  readonly buyerPolishedArtifactTable: boolean;
  readonly authorityChainLabel?: string;
  /** When set, includes TB-2200 post-finalize package changes anchor. */
  readonly hasManifestId?: boolean;
  /** When true, includes FND-110 correction-status anchor on Activity. */
  readonly showAssessmentCorrectionStatus?: boolean;
  /** When false, omits the failure-details anchor (Do this next owns recovery). */
  readonly showFailureDetails?: boolean;
};

/** Anchor targets on the committed review workspace Activity tab (`reviewTab=activity`). */
export function buildRunDetailActivityTabSections(
  args: BuildRunDetailActivityTabSectionsArgs,
): ProvenanceSection[] {
  const sections: ProvenanceSection[] = [
    { id: "pipeline-timeline", label: "Recent lifecycle events" },
    { id: "pipeline-stages", label: "Review progress" },
  ];

  if (args.hasManifestId === true) {
    sections.push({ id: "package-changes-since-finalize", label: "What changed since finalize" });
  }

  if (args.showAssessmentCorrectionStatus === true) {
    sections.push({
      id: RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID,
      label: "Assessment correction status",
    });
  }

  const authorityChainLabel = args.authorityChainLabel?.trim() ?? "";

  if (authorityChainLabel.length > 0) {
    sections.push({ id: "authority-chain", label: authorityChainLabel });
  }

  if (args.showFailureDetails !== false) {
    sections.push({ id: "review-failure-details", label: "Failure details" });
  }

  sections.push({ id: "records-and-diagnostics", label: "Records and diagnostics" });

  if (!args.buyerPolishedArtifactTable) {
    sections.push({ id: "agent-forensics", label: "Diagnostics" });
  }

  return sections;
}
