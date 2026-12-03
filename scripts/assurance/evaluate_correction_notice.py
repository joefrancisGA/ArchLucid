"""Offline notice triage for a reviewed historical correction, with no delivery capability."""

from enum import Enum


class Materiality(Enum):
    VERIFIED_MATERIAL = "verified-material"
    VERIFIED_NO_CHANGE = "verified-no-change"
    INCONCLUSIVE = "inconclusive"


class NoticeObligation(Enum):
    RECORDED_REQUIRED = "recorded-required"
    RECORDED_NONE = "recorded-none"
    UNRESOLVED = "unresolved"


def preview_notice(materiality: Materiality, obligation: NoticeObligation, *,
                   scope_verified: bool) -> str:
    """Return a recommendation. Only reviewed inputs may establish a required notice."""
    if scope_verified is not True:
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
