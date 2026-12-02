"""Compare two normalized FND-083 staging observations without contacting a deployment."""
import argparse
import json
from pathlib import Path
import re

CASES = {
    "authority": "completed",
    "securenow-full": "completed",
    "securenow-carry-forward": "completed",
    "securenow-partial-identity": "incomplete",
}
LABEL = re.compile(r"[a-z0-9][a-z0-9._-]{0,95}")
SHA256 = re.compile(r"[a-f0-9]{64}")
MAX_BYTES = 256_000


class EvidenceError(ValueError):
    """A stable reason code, without identifiers or raw evidence."""


def require(condition, code):
    if not condition:
        raise EvidenceError(code)


def fields(value, expected, code):
    require(type(value) is dict and value.keys() == set(expected.split()), code)


def digest(value):
    return type(value) is str and SHA256.fullmatch(value) is not None


def labels(values):
    return (type(values) is list and len(values) <= 64
            and all(type(value) is str and LABEL.fullmatch(value) for value in values))


def checkpoints(value):
    require(type(value) is dict and 0 < len(value) <= 64 and labels(list(value)), "checkpoint_shape")
    for checkpoint in value.values():
        fields(checkpoint, "version reference attempts fence", "checkpoint_shape")
        require(digest(checkpoint["version"]) and digest(checkpoint["reference"])
                and type(checkpoint["attempts"]) is int and checkpoint["attempts"] > 0
                and type(checkpoint["fence"]) is int and checkpoint["fence"] > 0, "checkpoint_shape")


def inspect(packet, observe):
    fields(packet, "format scope api_image worker_image cohort observe enforce cases", "packet_shape")
    require(packet["format"] == "fnd083-staging-v1" and
            all(digest(packet[key]) for key in ("scope", "api_image", "worker_image", "cohort")), "packet_pins")
    require(packet["observe"] is observe and packet["enforce"] is False, "not_observation_only")
    fields(packet["cases"], " ".join(CASES), "missing_or_unexpected_case")
    executions = set()
    for name, expected in CASES.items():
        case = packet["cases"][name]
        fields(case, "execution fixture disposition receipt publication before after redelivered_stage decisions diagnostic_error",
               "case_shape")
        require(digest(case["execution"]) and digest(case["fixture"])
                and case["execution"] not in executions, "case_pins")
        executions.add(case["execution"])
        require(case["diagnostic_error"] is False, "diagnostic_error")
        require(case["disposition"] == expected and labels(case["publication"]), "incorrect_disposition")
        if expected == "completed":
            require(case["receipt"] == "legacy" and len(case["publication"]) == 1, "unexpected_publication")
        else:
            require(case["receipt"] == "none" and not case["publication"], "incomplete_published")
        checkpoints(case["before"])
        checkpoints(case["after"])
        stage = case["redelivered_stage"]
        require(type(stage) is str and stage in case["before"], "missing_redelivery_stage")
        require(case["before"] == case["after"], "checkpoint_changed_on_redelivery")
        decisions = case["decisions"]
        require(type(decisions) is list and len(decisions) <= 128, "decisions_shape")
        if not observe:
            require(not decisions, "unexpected_control_diagnostics")
            continue
        recovered = False
        for decision in decisions:
            fields(decision, "stage mode decision legacy_reuse redelivery", "decisions_shape")
            require(labels([decision["stage"]]) and decision["mode"] == "shadow"
                    and decision["decision"] in ("reuse", "recompute", "blocked")
                    and type(decision["legacy_reuse"]) is bool
                    and type(decision["redelivery"]) is bool, "decisions_shape")
            if decision["redelivery"] and decision["stage"] == stage:
                require(decision["decision"] == "reuse" and decision["legacy_reuse"], "redelivery_reuse_disagrees")
                recovered = True
        require(recovered, "missing_shadow_reuse_observation")
    return executions


def compare(control, shadow):
    plain = inspect(control, False)
    observed = inspect(shadow, True)
    require(plain.isdisjoint(observed), "reused_execution")
    for key in ("scope", "api_image", "worker_image", "cohort"):
        require(control[key] == shadow[key], "cohort_pin_mismatch")
    for name in CASES:
        off, on = control["cases"][name], shadow["cases"][name]
        for key in ("fixture", "disposition", "receipt", "publication", "redelivered_stage"):
            require(off[key] == on[key], "behavior_mismatch")
        require(off["before"].keys() == on["before"].keys(), "checkpoint_stage_mismatch")
    return {"result": "pass", "compared_cases": len(CASES), "scope": "supplied_observation_packets"}


def unique_object(pairs):
    obj = dict(pairs)
    require(len(obj) == len(pairs), "duplicate_evidence_key")
    return obj


def load_packet(path):
    with path.open("rb") as stream:
        raw = stream.read(MAX_BYTES + 1)
    require(len(raw) <= MAX_BYTES, "evidence_too_large")
    return json.loads(raw, object_pairs_hook=unique_object)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--off", type=Path, required=True)
    parser.add_argument("--on", type=Path, required=True)
    args = parser.parse_args(argv)
    try:
        print(json.dumps(compare(load_packet(args.off), load_packet(args.on)), sort_keys=True))
        return 0
    except EvidenceError as error:
        print(json.dumps({"result": "fail", "reason": str(error)}))
    except (OSError, ValueError, RecursionError):
        print(json.dumps({"result": "fail", "reason": "invalid_evidence_input"}))
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
