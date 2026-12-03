"use client";

import { usePathname } from "next/navigation";

import {
  EvidenceOrientationSourcesSectionView,
  type EvidenceOrientationSourcesSectionViewProps,
} from "@/components/evidence-orientation/EvidenceOrientationSourcesSectionView";
import { useWhereToGoNextVisible } from "@/components/WhereToGoNextPreferenceProvider";
import {
  filterWhereToGoNextFollowUpLinks,
  isWhereToGoNextFollowUpsTitle,
} from "@/lib/evidence-orientation/where-to-go-next-follow-up-links";
import { filterOrientationSourcesForJobContext } from "@/lib/evidence-orientation/job-context-orientation-sources-filter";

export type { EvidenceOrientationSourcesLayout } from "@/components/evidence-orientation/EvidenceOrientationSourcesSectionView";

export type EvidenceOrientationSourcesSectionProps = EvidenceOrientationSourcesSectionViewProps & {
  /** Keep explicitly curated administration follow-ups on product integration surfaces. */
  readonly preserveAdminFollowUps?: boolean;
  /** Optional cap for job-context follow-up filtering; omit to use the shared default. */
  readonly maxLinks?: number;
};

/** Preference- and route-aware Sources band for surfaces that need operator follow-up filtering. */
export function EvidenceOrientationSourcesSection({
  links,
  preserveAdminFollowUps = false,
  maxLinks,
  ...view
}: EvidenceOrientationSourcesSectionProps): React.JSX.Element | null {
  const pathname = usePathname() ?? "/";
  const whereToGoNextVisible = useWhereToGoNextVisible();

  if (!whereToGoNextVisible) {
    return null;
  }

  const isFollowUp = isWhereToGoNextFollowUpsTitle(view.title);
  const adminFilteredLinks = isFollowUp && !preserveAdminFollowUps
    ? filterWhereToGoNextFollowUpLinks(links)
    : links;
  const resolvedLinks = isFollowUp
    ? filterOrientationSourcesForJobContext(adminFilteredLinks, pathname, maxLinks)
    : adminFilteredLinks;

  return <EvidenceOrientationSourcesSectionView {...view} links={resolvedLinks} />;
}
