import { EvidenceOrientationClaimCallout } from "@/components/evidence-orientation/EvidenceOrientationClaimCallout";
import { EvidenceOrientationSourcesSectionView } from "@/components/evidence-orientation/EvidenceOrientationSourcesSectionView";
import { EvidenceOrientationStripShell } from "@/components/evidence-orientation/EvidenceOrientationStripShell";
import {
  EVIDENCE_CLAIM_STYLE,
  EVIDENCE_SOURCES_STYLE,
} from "@/components/evidence-orientation/evidence-orientation-styles";
import { resolveClaimDisciplineForStrip } from "@/lib/claim-discipline-policy";
import { EVALUATION_SOURCES_TITLE } from "@/lib/evaluation-sources-title";
import {
  WELCOME_CLAIM_DISCIPLINE,
  WELCOME_SOURCES,
  WELCOME_SOURCES_INTRO,
} from "@/lib/welcome-evidence-copy";

/** The public evaluation strip is unrelated to signed-in follow-up visibility. */
export function WelcomeEvidenceOrientationStrip(): React.JSX.Element {
  const claim = resolveClaimDisciplineForStrip("welcome", WELCOME_CLAIM_DISCIPLINE);

  return (
    <EvidenceOrientationStripShell testId="welcome-orientation" margin="mt-10" align="text-left">
      <EvidenceOrientationSourcesSectionView
        testId="welcome-sources"
        headingId="welcome-sources-heading"
        title={EVALUATION_SOURCES_TITLE}
        intro={WELCOME_SOURCES_INTRO}
        links={WELCOME_SOURCES}
        style={EVIDENCE_SOURCES_STYLE.evaluationMuted}
        distinguishFollowUpDestinations={false}
      />
      {claim === undefined ? null : (
        <EvidenceOrientationClaimCallout
          testId="welcome-claim-discipline"
          stripSlug="welcome"
          body={claim}
          heading={{ text: "Marketing orientation only" }}
          style={EVIDENCE_CLAIM_STYLE.evaluationCaution}
        />
      )}
    </EvidenceOrientationStripShell>
  );
}
