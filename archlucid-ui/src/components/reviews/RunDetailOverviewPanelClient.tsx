"use client";

import { RunDetailOverviewTab, type RunDetailOverviewTabProps } from "@/components/reviews/RunDetailOverviewTab";
import { useReviewDetailTabNavigation } from "@/components/reviews/use-review-detail-tab-navigation";

export function RunDetailOverviewPanelClient(
  props: Omit<RunDetailOverviewTabProps, "onNavigateTab">,
): React.JSX.Element {
  const navigateTab = useReviewDetailTabNavigation();

  return <RunDetailOverviewTab {...props} onNavigateTab={navigateTab} />;
}
