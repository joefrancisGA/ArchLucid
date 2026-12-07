"""Offline notice triage for a reviewed historical correction, with no delivery capability."""

from enum import Enum
from dataclasses import dataclass


class Materiality(Enum):
    VERIFIED_MATERIAL = "verified-material"
    VERIFIED_NO_CHANGE = "verified-no-change"
    INCONCLUSIVE = "inconclusive"


class NoticeObligation(Enum):
    RECORDED_REQUIRED = "recorded-required"
    RECORDED_NONE = "recorded-none"
    UNRESOLVED = "unresolved"


def preview_notice(materiality: Materiality, obligation: NoticeObligation, *,
                   scope_verified: bool, human_adjudication_pending: bool = False) -> str:
    """Return a recommendation. Only reviewed inputs may establish a required notice."""
    if scope_verified is not True or human_adjudication_pending is True:
        return "review-required"
    if obligation is NoticeObligation.RECORDED_REQUIRED:
        return "notice-required"
    if obligation is NoticeObligation.UNRESOLVED or materiality is Materiality.INCONCLUSIVE:
        return "review-required"
    if obligation is NoticeObligation.RECORDED_NONE and materiality is Materiality.VERIFIED_MATERIAL:
        return "notice-required"
    if obligation is NoticeObligation.RECORDED_NONE and materiality is Materiality.VERIFIED_NO_CHANGE:
        return "log-only"
    return "review-required"


@dataclass(frozen=True)
class ReviewedCorrection:
    scope: tuple[str, str, str]
    correction_id: str
    materiality: Materiality
    obligation: NoticeObligation
    scope_verified: bool
    human_adjudication_pending: bool = False


def preview_distinct_notices(corrections):
    """One offline decision per exact scope/correction. A conflict cannot authorize delivery."""
    result = {}
    for correction in corrections:
        if (correction.scope_verified is not True or len(correction.scope) != 3
                or any(not isinstance(part, str) or not part.strip() for part in correction.scope)
                or not isinstance(correction.correction_id, str) or not correction.correction_id.strip()):
            raise ValueError("Each correction requires an independently verified exact scope and identity")
        key = (*correction.scope, correction.correction_id)
        result.setdefault(key, set()).add(
            (correction.materiality, correction.obligation, correction.human_adjudication_pending))
    distinct: dict[tuple[str, ...], str] = {}
    for key, inputs in sorted(result.items()):
        if len(inputs) != 1:
            distinct[key] = "review-required"
            continue
        materiality, obligation, human_adjudication_pending = next(iter(inputs))
        distinct[key] = preview_notice(
            materiality,
            obligation,
            scope_verified=True,
            human_adjudication_pending=human_adjudication_pending,
        )
    return distinct
