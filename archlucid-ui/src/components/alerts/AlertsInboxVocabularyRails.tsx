"use client";

import { AlertRulesAlertsInboxVocabularyRail } from "@/components/AlertRulesAlertsInboxVocabularyRail";
import { AlertsFindingsVocabularyRail } from "@/components/AlertsFindingsVocabularyRail";

/** Pairwise vocabulary rails for the full-shell alerts inbox (hidden when buyer-polished). */
export function AlertsInboxVocabularyRails(): React.JSX.Element {
  return (
    <>
      <AlertRulesAlertsInboxVocabularyRail currentSurfaceId="alerts-inbox" />
      <AlertsFindingsVocabularyRail currentSurfaceId="alerts-inbox" />
    </>
  );
}
