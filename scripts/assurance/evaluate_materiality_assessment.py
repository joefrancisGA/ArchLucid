"""Offline FND-109 campaign materiality mirror (default criteria + notice triage)."""

from dataclasses import dataclass
from enum import Enum
from typing import Iterable

from evaluate_correction_notice import Materiality, NoticeObligation, preview_notice


class CampaignMateriality(Enum):
    VERIFIED_MATERIAL = "VerifiedMaterial"
    VERIFIED_NO_CHANGE = "VerifiedNoChange"
    INCONCLUSIVE = "Inconclusive"


class FindingChange(Enum):
    INCONCLUSIVE = "Inconclusive"
    UNCHANGED = "Unchanged"
    WORDING_ONLY = "WordingOnly"
    DECISION_CHANGED = "DecisionChanged"
    RECOMMENDATION_EVIDENCE_LOST = "RecommendationEvidenceLost"


SEVERITY_RANK = {
    "Info": 0,
    "Warning": 1,
    "Error": 2,
    "Critical": 3,
}

DEFAULT_CRITERIA_VERSION = "default-v1"
DECISION_BASIS_KEY = "decision-1"


@dataclass(frozen=True)
class FindingObservation:
    finding_id: str
    severity: str
    finding_type: str = "access-boundary"
    evidence_refs: tuple[str, ...] = ("inventory:acl",)
    recommended_actions: tuple[str, ...] = ("Review",)


def compare_observations(
    original: FindingObservation,
    corrected: FindingObservation,
    *,
    has_comparable_evidence_coverage: bool,
) -> FindingChange:
    if not has_comparable_evidence_coverage:
        return FindingChange.INCONCLUSIVE

    if original.finding_id != corrected.finding_id:
        return FindingChange.INCONCLUSIVE

    original_evidence = {ref for ref in original.evidence_refs if ref.strip()}
    corrected_evidence = {ref for ref in corrected.evidence_refs if ref.strip()}

    if original.recommended_actions:
        if not original_evidence:
            return FindingChange.INCONCLUSIVE

        if not original_evidence.issubset(corrected_evidence):
            return FindingChange.RECOMMENDATION_EVIDENCE_LOST

    if (
        original.severity != corrected.severity
        or original.finding_type != corrected.finding_type
        or original.recommended_actions != corrected.recommended_actions
        or original_evidence != corrected_evidence
    ):
        return FindingChange.DECISION_CHANGED

    return FindingChange.UNCHANGED


def rollup_materiality(changes: Iterable[FindingChange]) -> CampaignMateriality:
    rolled = CampaignMateriality.VERIFIED_NO_CHANGE

    for change in changes:
        if change == FindingChange.DECISION_CHANGED:
            return CampaignMateriality.VERIFIED_MATERIAL

        if change == FindingChange.INCONCLUSIVE:
            rolled = CampaignMateriality.INCONCLUSIVE

    return rolled


def requires_human_adjudication(
    change: FindingChange,
    original: FindingObservation | None,
    corrected: FindingObservation | None,
) -> bool:
    if change in (FindingChange.INCONCLUSIVE, FindingChange.RECOMMENDATION_EVIDENCE_LOST):
        return True

    if change != FindingChange.DECISION_CHANGED:
        return False

    if original is None or corrected is None:
        return True

    original_rank = SEVERITY_RANK.get(original.severity, -1)
    corrected_rank = SEVERITY_RANK.get(corrected.severity, -1)

    return original_rank >= SEVERITY_RANK["Error"] or corrected_rank >= SEVERITY_RANK["Error"]


def assess_campaign(
    *,
    original: list[FindingObservation],
    corrected: list[FindingObservation],
    has_comparable_evidence_coverage: bool,
    obligation: NoticeObligation,
    scope_verified: bool,
) -> tuple[CampaignMateriality, bool, str, str]:
    before = {row.finding_id: row for row in original}
    after = {row.finding_id: row for row in corrected}
    finding_ids = sorted(set(before) | set(after))

    changes: list[FindingChange] = []
    pending = False

    for finding_id in finding_ids:
        if finding_id in before and finding_id in after:
            change = compare_observations(
                before[finding_id],
                after[finding_id],
                has_comparable_evidence_coverage=has_comparable_evidence_coverage,
            )
        else:
            change = FindingChange.INCONCLUSIVE

        changes.append(change)

        if requires_human_adjudication(
            change,
            before.get(finding_id),
            after.get(finding_id),
        ):
            pending = True

    materiality = rollup_materiality(changes)
    notice_materiality = {
        CampaignMateriality.VERIFIED_MATERIAL: Materiality.VERIFIED_MATERIAL,
        CampaignMateriality.VERIFIED_NO_CHANGE: Materiality.VERIFIED_NO_CHANGE,
        CampaignMateriality.INCONCLUSIVE: Materiality.INCONCLUSIVE,
    }[materiality]

    notice = preview_notice(
        notice_materiality,
        obligation,
        scope_verified=scope_verified,
        human_adjudication_pending=pending,
    )

    return materiality, pending, notice, DEFAULT_CRITERIA_VERSION