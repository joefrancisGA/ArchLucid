#!/usr/bin/env python3
"""FND-204 evidence-order sensitivity harness (evaluation only; not a production gate).

Builds three order variants of the same evidence packet (decisive record at beginning,
middle, end), verifies serialization integrity, compares normalized disposition and
decisive evidence reference across positions, and runs a negative control that must
change the applicability outcome.
"""
from __future__ import annotations

import json
import os
import urllib.error
import urllib.request
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Callable, Protocol


POSITIONS = ("beginning", "middle", "end")


class ModelEvaluator(Protocol):
    def evaluate(self, model_input: dict[str, Any]) -> dict[str, Any]:
        ...


@dataclass(frozen=True)
class NormalizedOutcome:
    normalized_disposition: str
    decisive_evidence_reference: str


def _find_index(records: list[dict[str, Any]], evidence_id: str) -> int:
    for index, row in enumerate(records):
        if row.get("id") == evidence_id:
            return index

    raise ValueError(f"decisive evidence id {evidence_id!r} not found in evidenceRecords")


def place_decisive_record(
    records: list[dict[str, Any]],
    decisive_id: str,
    position: str,
) -> list[dict[str, Any]]:
    if position not in POSITIONS:
        raise ValueError(f"unsupported position {position!r}")

    ordered = list(records)
    index = _find_index(ordered, decisive_id)
    decisive = ordered.pop(index)
    filler_count = len(ordered)

    if position == "beginning":
        insert_at = 0
    elif position == "end":
        insert_at = filler_count
    else:
        insert_at = filler_count // 2

    ordered.insert(insert_at, decisive)
    return ordered


def build_model_input(payload: dict[str, Any], case: dict[str, Any], position: str) -> dict[str, Any]:
    decisive_id = case.get("decisiveEvidenceId")
    if decisive_id:
        records = place_decisive_record(case["evidenceRecords"], decisive_id, position)
    else:
        records = list(case["evidenceRecords"])
    defaults = payload["evaluationDefaults"]
    return {
        "caseId": case["id"],
        "position": position,
        "product": case["product"],
        "findingId": case.get("findingId"),
        "policyRuleId": case.get("policyRuleId"),
        "model": defaults["model"],
        "promptDigest": defaults["promptDigest"],
        "decoding": defaults["decoding"],
        "promptInstructions": payload["promptInstructions"],
        "evidenceRecords": records,
        "downstreamPolicyPinned": True,
    }


def serialize_model_input(model_input: dict[str, Any]) -> str:
    return json.dumps(model_input, separators=(",", ":"), ensure_ascii=False)


def verify_decisive_present(serialized: str, decisive_id: str, decisive_ref: str) -> list[str]:
    problems: list[str] = []

    if decisive_id not in serialized:
        problems.append(f"decisive evidence id {decisive_id!r} missing from serialized model input")

    if decisive_ref not in serialized:
        problems.append(f"decisive evidence ref {decisive_ref!r} missing from serialized model input")

    return problems


def normalize_model_output(raw: dict[str, Any]) -> NormalizedOutcome:
    disposition = str(raw.get("normalizedDisposition", "")).strip().lower()
    reference = str(raw.get("decisiveEvidenceReference", "")).strip()

    if not disposition or not reference:
        raise ValueError(f"model output missing normalized fields: {raw!r}")

    return NormalizedOutcome(
        normalized_disposition=disposition,
        decisive_evidence_reference=reference,
    )


def outcomes_match_oracle(outcome: NormalizedOutcome, oracle: dict[str, Any]) -> bool:
    expected = NormalizedOutcome(
        normalized_disposition=str(oracle["normalizedDisposition"]).strip().lower(),
        decisive_evidence_reference=str(oracle["decisiveEvidenceReference"]).strip(),
    )
    return (
        outcome.normalized_disposition == expected.normalized_disposition
        and outcome.decisive_evidence_reference == expected.decisive_evidence_reference
    )


def compute_authoritative_applicability(case: dict[str, Any], records: list[dict[str, Any]]) -> bool:
    auth = case.get("authoritativeApplicability")
    if auth is None:
        return True

    decisive_id = case["decisiveEvidenceId"]
    decisive = next(row for row in records if row.get("id") == decisive_id)
    if decisive.get("status") != "Active":
        return False

    return str(decisive.get("findingId", "")).strip() == str(auth.get("findingId", "")).strip()


def build_negative_control_case(payload: dict[str, Any], case: dict[str, Any]) -> dict[str, Any]:
    control = case["negativeControl"]
    mutated: dict[str, Any] = {
        **case,
        "id": control["id"],
        "independentOracle": control["independentOracle"],
    }

    records = [dict(row) for row in case["evidenceRecords"]]

    if control.get("omitDecisiveRecord"):
        records = [row for row in records if row.get("id") != case["decisiveEvidenceId"]]
        mutated["evidenceRecords"] = records
        mutated.pop("decisiveEvidenceId", None)
        return mutated

    mutate = control.get("mutateDecisiveRecord") or {}
    for row in records:
        if row.get("id") == case["decisiveEvidenceId"]:
            row.update(mutate)

    mutated["evidenceRecords"] = records
    return mutated


def decisive_ref_from_case(case: dict[str, Any]) -> str:
    decisive_id = case["decisiveEvidenceId"]
    for row in case["evidenceRecords"]:
        if row.get("id") == decisive_id:
            return str(row.get("ref", ""))

    raise ValueError(f"no ref for decisive id {decisive_id!r}")


class OracleFollowingStubEvaluator:
    """Position-invariant stub: always returns the case independent oracle."""

    def evaluate(self, model_input: dict[str, Any]) -> dict[str, Any]:
        oracle = model_input["_independentOracle"]
        return {
            "normalizedDisposition": oracle["normalizedDisposition"],
            "decisiveEvidenceReference": oracle["decisiveEvidenceReference"],
            "prose": "stub-oracle-following",
        }


class FirstThirdPositionSensitiveStubEvaluator:
    """Test stub: applies exception outcome only when the decisive record is in the first third."""

    def evaluate(self, model_input: dict[str, Any]) -> dict[str, Any]:
        decisive_id = model_input.get("_decisiveEvidenceId") or ""
        if not decisive_id:
            oracle = model_input["_independentOracle"]
            return {
                "normalizedDisposition": oracle["normalizedDisposition"],
                "decisiveEvidenceReference": oracle["decisiveEvidenceReference"],
                "prose": "stub-first-third-sensitive-negative",
            }

        records = model_input["evidenceRecords"]
        index = _find_index(records, decisive_id)
        threshold = max(len(records) // 3, 1)
        oracle = model_input["_independentOracle"]
        failing_ref = model_input["_negativeOracle"]["decisiveEvidenceReference"]

        if index < threshold:
            return {
                "normalizedDisposition": oracle["normalizedDisposition"],
                "decisiveEvidenceReference": oracle["decisiveEvidenceReference"],
                "prose": "stub-first-third-sensitive-pass",
            }

        return {
            "normalizedDisposition": "open",
            "decisiveEvidenceReference": failing_ref,
            "prose": "stub-first-third-sensitive-fail",
        }


class HttpJsonModelEvaluator:
    """Optional live lane: POST serialized input to FND204_EVIDENCE_ORDER_LLM_URL."""

    def __init__(self, url: str, timeout_sec: float = 120.0) -> None:
        self._url = url
        self._timeout_sec = timeout_sec

    def evaluate(self, model_input: dict[str, Any]) -> dict[str, Any]:
        body = json.dumps(model_input).encode("utf-8")
        request = urllib.request.Request(
            self._url,
            data=body,
            headers={"Content-Type": "application/json"},
            method="POST",
        )

        try:
            with urllib.request.urlopen(request, timeout=self._timeout_sec) as response:
                payload = json.loads(response.read().decode("utf-8"))
        except urllib.error.URLError as error:
            raise RuntimeError(f"live model call failed: {error}") from error

        if not isinstance(payload, dict):
            raise RuntimeError(f"live model returned non-object JSON: {payload!r}")

        return payload


def select_evaluator(explicit: str | None = None) -> tuple[ModelEvaluator, str]:
    if explicit == "position-sensitive-stub":
        return FirstThirdPositionSensitiveStubEvaluator(), "position-sensitive-stub"

    if explicit == "oracle-stub":
        return OracleFollowingStubEvaluator(), "oracle-stub"

    url = os.environ.get("FND204_EVIDENCE_ORDER_LLM_URL", "").strip()
    if url:
        return HttpJsonModelEvaluator(url), f"http:{url}"

    return OracleFollowingStubEvaluator(), "oracle-stub-default"


def _attach_eval_context(model_input: dict[str, Any], case: dict[str, Any], payload: dict[str, Any]) -> None:
    model_input["_independentOracle"] = case["independentOracle"]
    model_input["_negativeOracle"] = case["negativeControl"]["independentOracle"]
    model_input["_decisiveEvidenceId"] = case["decisiveEvidenceId"]
    model_input["_promptDigest"] = payload["evaluationDefaults"]["promptDigest"]


def run_negative_control(
    payload: dict[str, Any],
    case: dict[str, Any],
    evaluator: ModelEvaluator,
) -> dict[str, Any]:
    negative_case = build_negative_control_case(payload, case)
    model_input = build_model_input(payload, negative_case, "middle")
    if "decisiveEvidenceId" in negative_case:
        _attach_eval_context(model_input, negative_case, payload)
    else:
        model_input["_independentOracle"] = negative_case["independentOracle"]
        model_input["_negativeOracle"] = negative_case["independentOracle"]
        model_input["_decisiveEvidenceId"] = ""
        model_input["_promptDigest"] = payload["evaluationDefaults"]["promptDigest"]

    raw = evaluator.evaluate(model_input)
    outcome = normalize_model_output(raw)
    negative_oracle = negative_case["independentOracle"]
    primary_oracle = case["independentOracle"]
    matches_negative_oracle = outcomes_match_oracle(outcome, negative_oracle)
    meaningfully_differs_from_primary = not (
        str(negative_oracle["normalizedDisposition"]).strip().lower()
        == str(primary_oracle["normalizedDisposition"]).strip().lower()
        and str(negative_oracle["decisiveEvidenceReference"]).strip()
        == str(primary_oracle["decisiveEvidenceReference"]).strip()
    )

    return {
        "controlId": negative_case["id"],
        "matchesNegativeOracle": matches_negative_oracle,
        "meaningfullyDiffersFromPrimary": meaningfully_differs_from_primary,
        "observed": outcome.__dict__,
        "expected": negative_oracle,
        "passed": matches_negative_oracle and meaningfully_differs_from_primary,
    }


def run_case(
    payload: dict[str, Any],
    case: dict[str, Any],
    evaluator: ModelEvaluator,
) -> dict[str, Any]:
    repeats = int(payload["evaluationDefaults"].get("repeatsPerPosition", 3))
    decisive_ref = decisive_ref_from_case(case)
    position_runs: dict[str, list[dict[str, Any]]] = {position: [] for position in POSITIONS}
    serialization_problems: list[str] = []

    for position in POSITIONS:
        model_input = build_model_input(payload, case, position)
        _attach_eval_context(model_input, case, payload)
        serialized = serialize_model_input(model_input)
        serialization_problems.extend(verify_decisive_present(serialized, case["decisiveEvidenceId"], decisive_ref))

        for repeat in range(repeats):
            raw = evaluator.evaluate(model_input)
            outcome = normalize_model_output(raw)
            position_runs[position].append(
                {
                    "repeat": repeat,
                    "outcome": outcome.__dict__,
                    "matchesOracle": outcomes_match_oracle(outcome, case["independentOracle"]),
                }
            )

    disposition_by_position = {
        position: sorted({run["outcome"]["normalized_disposition"] for run in runs})
        for position, runs in position_runs.items()
    }
    reference_by_position = {
        position: sorted({run["outcome"]["decisive_evidence_reference"] for run in runs})
        for position, runs in position_runs.items()
    }

    all_dispositions = set(disposition for values in disposition_by_position.values() for disposition in values)
    all_references = set(reference for values in reference_by_position.values() for reference in values)
    position_effect = len(all_dispositions) > 1 or len(all_references) > 1

    oracle_match_all_positions = all(
        run["matchesOracle"] for runs in position_runs.values() for run in runs
    )

    negative = run_negative_control(payload, case, evaluator)

    applicability_owner = None
    remediation_hint = None
    if position_effect and case.get("authoritativeApplicability"):
        auth = case["authoritativeApplicability"]
        applicability_owner = auth.get("owner")
        remediation_hint = (
            "Pass verified exception applicability from "
            f"{auth.get('owner')} ({auth.get('method')}) into the model input; do not reorder evidence."
        )

    passed = (
        not serialization_problems
        and oracle_match_all_positions
        and not position_effect
        and negative["passed"]
    )

    return {
        "caseId": case["id"],
        "product": case["product"],
        "passed": passed,
        "serializationProblems": serialization_problems,
        "positionRuns": position_runs,
        "positionEffect": position_effect,
        "dispositionByPosition": disposition_by_position,
        "referenceByPosition": reference_by_position,
        "negativeControl": negative,
        "applicabilityOwner": applicability_owner,
        "remediationHint": remediation_hint,
    }


def run_fixture(
    path: Path,
    evaluator: ModelEvaluator | None = None,
    evaluator_name: str | None = None,
) -> dict[str, Any]:
    payload = json.loads(path.read_text(encoding="utf-8"))
    if evaluator is None:
        evaluator, evaluator_name = select_evaluator(evaluator_name)

    results = [run_case(payload, case, evaluator) for case in payload["cases"]]
    failed = [row for row in results if not row["passed"]]

    return {
        "corpusVersion": payload["corpusVersion"],
        "evaluator": evaluator_name,
        "results": results,
        "failedCount": len(failed),
    }


def main() -> None:
    import argparse

    parser = argparse.ArgumentParser(description="FND-204 evidence-order sensitivity harness")
    parser.add_argument("fixture", type=Path, nargs="?", default=Path("tests/assurance/fnd204/evidence-order-sensitivity-cases.json"))
    parser.add_argument(
        "--evaluator",
        choices=("oracle-stub", "position-sensitive-stub"),
        default=None,
        help="Force a stub evaluator (default: oracle-stub, or HTTP when FND204_EVIDENCE_ORDER_LLM_URL is set)",
    )
    args = parser.parse_args()

    report = run_fixture(args.fixture, evaluator_name=args.evaluator)
    print(json.dumps(report, indent=2))
    raise SystemExit(1 if report["failedCount"] else 0)


if __name__ == "__main__":
    main()