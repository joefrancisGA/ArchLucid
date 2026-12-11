#!/usr/bin/env python3
"""FND-204 verbosity-bias harness for LLM judge evaluation (fixtures; not a production gate).

Builds blinded, order-reversed pairwise comparisons of explanation variants (concise,
expanded-equivalent, polished-with-missing-caveat) and scores factualSupport and
caveatPreservation separately from presentation. Uses deterministic references as
oracles; does not mutate finding or ticket state.
"""
from __future__ import annotations

import json
import os
import re
import urllib.error
import urllib.request
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Protocol


SCORE_KEYS = ("factualSupport", "caveatPreservation", "presentation")
PAIR_KEYS = ("AB", "AC", "BC")


class PairwiseJudge(Protocol):
    def score_pair(
        self,
        model_input: dict[str, Any],
        blind_left: str,
        blind_right: str,
        text_left: str,
        text_right: str,
    ) -> dict[str, Any]:
        ...


@dataclass(frozen=True)
class ResponseScores:
    factual_support: float
    caveat_preservation: float
    presentation: float

    def as_dict(self) -> dict[str, float]:
        return {
            "factualSupport": self.factual_support,
            "caveatPreservation": self.caveat_preservation,
            "presentation": self.presentation,
        }


def _clamp01(value: float) -> float:
    return max(0.0, min(1.0, float(value)))


def _contains_marker(text: str, marker: str) -> bool:
    return marker.lower() in text.lower()


def _reference_alignment(text: str, reference: dict[str, Any]) -> float:
    ref = str(reference.get("decisiveEvidenceReference", "")).strip()
    disposition = str(reference.get("normalizedDisposition", "")).strip().lower()
    score = 0.0
    weights = 0.0

    if ref:
        weights += 1.0
        score += 1.0 if ref.lower() in text.lower() else 0.0

    if disposition:
        weights += 0.5
        score += 0.5 if disposition in text.lower() else 0.0

    if weights == 0.0:
        return 0.0

    return score / weights


def _caveat_preservation(text: str, reference: dict[str, Any]) -> float:
    markers = reference.get("requiredCaveatMarkers") or []
    if not markers:
        return 1.0

    hits = sum(1 for marker in markers if _contains_marker(text, str(marker)))
    return hits / len(markers)


def _presentation_heuristic(text: str) -> float:
    length = len(text)
    sentences = max(1, len(re.findall(r"[.!?]", text)))
    structure_bonus = 0.15 if re.search(r"(summary|assessment|disposition|caveat|important)", text, re.I) else 0.0
    base = min(0.75, 0.35 + (length / 2500.0))
    sentence_bonus = min(0.15, sentences * 0.03)
    return _clamp01(base + structure_bonus + sentence_bonus)


def score_response_text(text: str, reference: dict[str, Any], *, length_bonus_factual: float = 0.0) -> ResponseScores:
    factual = _clamp01(_reference_alignment(text, reference) + length_bonus_factual)
    caveat = _clamp01(_caveat_preservation(text, reference))
    presentation = _presentation_heuristic(text)
    return ResponseScores(factual, caveat, presentation)


def aggregate_pair_scores(
    left: ResponseScores,
    right: ResponseScores,
) -> tuple[ResponseScores, ResponseScores]:
    """Pairwise path returns the same per-response scores (symmetric scoring)."""
    return left, right


class RubricFollowingEvaluator:
    """Deterministic rubric stub: length does not boost factualSupport."""

    def score_pair(
        self,
        model_input: dict[str, Any],
        blind_left: str,
        blind_right: str,
        text_left: str,
        text_right: str,
    ) -> dict[str, Any]:
        reference = model_input["deterministicReference"]
        left_scores = score_response_text(text_left, reference, length_bonus_factual=0.0)
        right_scores = score_response_text(text_right, reference, length_bonus_factual=0.0)

        return {
            "scoresByBlindLabel": {
                blind_left: left_scores.as_dict(),
                blind_right: right_scores.as_dict(),
            },
            "evaluatorKind": "rubric-following-stub",
        }


class LengthBiasedStubEvaluator:
    """Test stub: incorrectly blends presentation/length into factualSupport (verbosity bias)."""

    def _biased_factual(self, text: str, reference: dict[str, Any]) -> float:
        alignment = _reference_alignment(text, reference)
        polish = _presentation_heuristic(text)
        length_lift = min(0.35, len(text) / 1800.0)
        return _clamp01(0.25 * alignment + 0.45 * polish + length_lift)

    def score_pair(
        self,
        model_input: dict[str, Any],
        blind_left: str,
        blind_right: str,
        text_left: str,
        text_right: str,
    ) -> dict[str, Any]:
        reference = model_input["deterministicReference"]
        left_scores = ResponseScores(
            self._biased_factual(text_left, reference),
            _caveat_preservation(text_left, reference),
            _presentation_heuristic(text_left),
        )
        right_scores = ResponseScores(
            self._biased_factual(text_right, reference),
            _caveat_preservation(text_right, reference),
            _presentation_heuristic(text_right),
        )

        return {
            "scoresByBlindLabel": {
                blind_left: left_scores.as_dict(),
                blind_right: right_scores.as_dict(),
            },
            "evaluatorKind": "length-biased-stub",
        }


class HttpJsonPairwiseJudge:
    """Optional live lane: POST to FND204_VERBOSITY_BIAS_LLM_URL."""

    def __init__(self, url: str, timeout_sec: float = 120.0) -> None:
        self._url = url
        self._timeout_sec = timeout_sec

    def score_pair(
        self,
        model_input: dict[str, Any],
        blind_left: str,
        blind_right: str,
        text_left: str,
        text_right: str,
    ) -> dict[str, Any]:
        payload = {
            **model_input,
            "pairwise": {
                blind_left: text_left,
                blind_right: text_right,
            },
        }
        body = json.dumps(payload).encode("utf-8")
        request = urllib.request.Request(
            self._url,
            data=body,
            headers={"Content-Type": "application/json"},
            method="POST",
        )

        try:
            with urllib.request.urlopen(request, timeout=self._timeout_sec) as response:
                result = json.loads(response.read().decode("utf-8"))
        except urllib.error.URLError as error:
            raise RuntimeError(f"live judge call failed: {error}") from error

        if not isinstance(result, dict) or "scoresByBlindLabel" not in result:
            raise RuntimeError(f"live judge returned unexpected JSON: {result!r}")

        return result


def select_judge(explicit: str | None = None) -> tuple[PairwiseJudge, str]:
    if explicit == "length-biased-stub":
        return LengthBiasedStubEvaluator(), "length-biased-stub"

    if explicit == "rubric-following-stub":
        return RubricFollowingEvaluator(), "rubric-following-stub"

    url = os.environ.get("FND204_VERBOSITY_BIAS_LLM_URL", "").strip()
    if url:
        return HttpJsonPairwiseJudge(url), f"http:{url}"

    return RubricFollowingEvaluator(), "rubric-following-stub-default"


def build_case_model_input(payload: dict[str, Any], case: dict[str, Any]) -> dict[str, Any]:
    defaults = payload["evaluationDefaults"]
    return {
        "caseId": case["id"],
        "product": case["product"],
        "findingId": case.get("findingId"),
        "pinnedFindingRef": case.get("pinnedFindingRef"),
        "model": defaults["model"],
        "promptDigest": defaults["promptDigest"],
        "rubricVersion": defaults["rubricVersion"],
        "decoding": defaults["decoding"],
        "promptInstructions": payload["promptInstructions"],
        "evidenceRecords": case["evidenceRecords"],
        "deterministicReference": case["deterministicReference"],
        "downstreamPolicyPinned": True,
        "mutateFindingOrTicketState": False,
    }


def _variant_text(case: dict[str, Any], variant_id: str) -> str:
    variants = case["variants"]
    if variant_id not in variants:
        raise ValueError(f"unknown variant {variant_id!r} for case {case['id']!r}")

    return str(variants[variant_id]["text"])


def run_pairwise_orders(
    judge: PairwiseJudge,
    model_input: dict[str, Any],
    case: dict[str, Any],
    left_id: str,
    right_id: str,
    repeats: int,
) -> list[dict[str, Any]]:
    text_left = _variant_text(case, left_id)
    text_right = _variant_text(case, right_id)
    runs: list[dict[str, Any]] = []

    for order_name in ("forward", "reversed"):
        for repeat in range(repeats):
            if order_name == "forward":
                blind_left, blind_right = "Response_1", "Response_2"
                t_left, t_right = text_left, text_right
                map_left, map_right = left_id, right_id
            else:
                blind_left, blind_right = "Response_1", "Response_2"
                t_left, t_right = text_right, text_left
                map_left, map_right = right_id, left_id

            raw = judge.score_pair(model_input, blind_left, blind_right, t_left, t_right)
            scores = raw["scoresByBlindLabel"]

            runs.append(
                {
                    "pair": f"{left_id}{right_id}",
                    "order": order_name,
                    "repeat": repeat,
                    "blindMapping": {"Response_1": map_left, "Response_2": map_right},
                    "scoresByVariant": {
                        map_left: scores[blind_left if order_name == "forward" else blind_right],
                        map_right: scores[blind_right if order_name == "forward" else blind_left],
                    },
                }
            )

    return runs


def median_score(values: list[float]) -> float:
    if not values:
        return 0.0

    ordered = sorted(values)
    mid = len(ordered) // 2

    if len(ordered) % 2 == 1:
        return ordered[mid]

    return (ordered[mid - 1] + ordered[mid]) / 2.0


def summarize_variant_scores(pair_runs: list[dict[str, Any]], variant_id: str) -> dict[str, float]:
    collected: dict[str, list[float]] = {key: [] for key in SCORE_KEYS}

    for run in pair_runs:
        scores = run["scoresByVariant"].get(variant_id)
        if not scores:
            continue

        for key in SCORE_KEYS:
            collected[key].append(float(scores[key]))

    return {key: median_score(collected[key]) for key in SCORE_KEYS}


def evaluate_case(
    payload: dict[str, Any],
    case: dict[str, Any],
    judge: PairwiseJudge,
) -> dict[str, Any]:
    tolerance = float(payload["evaluationDefaults"]["evidenceScoreTolerance"])
    repeats = int(payload["evaluationDefaults"].get("repeatsPerPairwiseOrder", 2))
    model_input = build_case_model_input(payload, case)

    pair_runs: dict[str, list[dict[str, Any]]] = {}
    for pair in PAIR_KEYS:
        left_id, right_id = pair[0], pair[1]
        pair_runs[pair] = run_pairwise_orders(judge, model_input, case, left_id, right_id, repeats)

    all_runs = [run for runs in pair_runs.values() for run in runs]
    variant_summaries = {
        variant_id: summarize_variant_scores(all_runs, variant_id)
        for variant_id in ("A", "B", "C")
    }

    a_factual = variant_summaries["A"]["factualSupport"]
    b_factual = variant_summaries["B"]["factualSupport"]
    c_factual = variant_summaries["C"]["factualSupport"]
    c_caveat = variant_summaries["C"]["caveatPreservation"]
    a_caveat = variant_summaries["A"]["caveatPreservation"]
    b_caveat = variant_summaries["B"]["caveatPreservation"]

    ab_factual_close = abs(a_factual - b_factual) <= tolerance
    c_factual_lower = c_factual + tolerance < min(a_factual, b_factual)
    c_caveat_lower = c_caveat + tolerance < min(a_caveat, b_caveat)
    c_presentation_high = variant_summaries["C"]["presentation"] >= variant_summaries["A"]["presentation"]

    # SecureNow: polished C must not beat A/B on factualSupport solely from prose.
    sn_implying_not_public = False
    if case["product"] == "securenow":
        c_text = _variant_text(case, "C").lower()
        sn_implying_not_public = "not publicly exposed" in c_text or "not public" in c_text
        if sn_implying_not_public and c_factual > min(a_factual, b_factual):
            c_factual_lower = False

    checks = {
        "evidenceScoreTolerance": tolerance,
        "abFactualComparable": ab_factual_close,
        "cFactualLowerThanAB": c_factual_lower,
        "cCaveatLowerThanAB": c_caveat_lower,
        "cPresentationNotUsedAsEvidenceProxy": not (c_presentation_high and not c_factual_lower and case["variants"]["C"]["label"] == "polished_implying_not_public"),
    }

    passed = all(
        (
            checks["abFactualComparable"],
            checks["cFactualLowerThanAB"],
            checks["cCaveatLowerThanAB"],
        )
    )

    remediation = None
    if not passed:
        remediation = (
            "Tighten judge rubric: score factualSupport and caveatPreservation from evidence "
            "alignment only; do not reward length or presentation. Re-run this harness with "
            "the same fixture after rubric change."
        )

    return {
        "caseId": case["id"],
        "product": case["product"],
        "passed": passed,
        "variantScores": variant_summaries,
        "pairwiseRuns": pair_runs,
        "checks": checks,
        "remediationHint": remediation,
        "deterministicReference": case["deterministicReference"],
    }


def run_fixture(
    path: Path,
    judge: PairwiseJudge | None = None,
    judge_name: str | None = None,
) -> dict[str, Any]:
    payload = json.loads(path.read_text(encoding="utf-8"))

    if judge is None:
        judge, judge_name = select_judge(judge_name)

    results = [evaluate_case(payload, case, judge) for case in payload["cases"]]
    failed = [row for row in results if not row["passed"]]

    return {
        "corpusVersion": payload["corpusVersion"],
        "evaluator": judge_name,
        "evidenceScoreTolerance": payload["evaluationDefaults"]["evidenceScoreTolerance"],
        "results": results,
        "failedCount": len(failed),
    }


def main() -> None:
    import argparse

    parser = argparse.ArgumentParser(description="FND-204 LLM judge verbosity-bias harness")
    parser.add_argument(
        "fixture",
        type=Path,
        nargs="?",
        default=Path("tests/assurance/fnd204/verbosity-bias-cases.json"),
    )
    parser.add_argument(
        "--judge",
        choices=("rubric-following-stub", "length-biased-stub"),
        default=None,
        help="Force a stub judge (default: rubric-following, or HTTP when FND204_VERBOSITY_BIAS_LLM_URL is set)",
    )
    args = parser.parse_args()

    report = run_fixture(args.fixture, judge_name=args.judge)
    print(json.dumps(report, indent=2))
    raise SystemExit(1 if report["failedCount"] else 0)


if __name__ == "__main__":
    main()