#!/usr/bin/env python3
"""Preview an FND-123 release evidence hold. Does not change release rules or authorize promotion."""

import argparse
import sys

import evaluate_operational_impact as impact
import paired_engine_evaluation as paired


def preview(*, release, suite_path, suite_pin, prediction_path, prediction_pin,
            observation_path=None, observation_pin=None):
    result = {"releaseSha": release, "promotionAuthorized": False, "decision": "would_hold"}
    if not isinstance(release, str) or not paired.REVISION.fullmatch(release):
        return {**result, "reason": "invalid_release_revision"}
    try:
        suite = paired.read(suite_path)
        prediction = paired.read(prediction_path)
        impact.pinned(suite, suite_pin, "suite")
        impact.pinned(prediction, prediction_pin, "prediction")
        if isinstance(prediction, dict):
            prediction_release = prediction.get("releaseSha")
            if (isinstance(prediction_release, str) and paired.REVISION.fullmatch(prediction_release)
                    and prediction_release != release):
                return {**result, "reason": "different_revision", "evidenceReleaseSha": prediction_release}

        if (observation_path is None) != (observation_pin is None):
            return {**result, "reason": "invalid_evidence", "detail": "Observation file and pin must travel together."}
        observed = paired.read(observation_path) if observation_path is not None else None
        report = impact.evaluate(suite, suite_pin, prediction, prediction_pin, release, observed, observation_pin)
    except FileNotFoundError:
        return {**result, "reason": "missing_evidence"}
    except (OSError, ValueError, TypeError, OverflowError) as error:
        return {**result, "reason": "invalid_evidence", "detail": str(error)}

    return {
        **result,
        "decision": "no_hold_from_this_check" if report["status"] == "pass" else result["decision"],
        "reason": {"pass": "exact_pinned_pass", "blocked": "regression_or_observed_hold",
                   "insufficient": "missing_cases"}[report["status"]],
        "assurance": report,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--release-sha", required=True)
    parser.add_argument("--suite", required=True)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--prediction", required=True)
    parser.add_argument("--prediction-sha256", required=True)
    parser.add_argument("--observations")
    parser.add_argument("--observations-sha256")
    args = parser.parse_args()
    result = preview(release=args.release_sha, suite_path=args.suite, suite_pin=args.suite_sha256,
                     prediction_path=args.prediction, prediction_pin=args.prediction_sha256,
                     observation_path=args.observations, observation_pin=args.observations_sha256)
    print(paired.canonical(result).decode("ascii"))
    return int(result["decision"] == "would_hold")


if __name__ == "__main__":
    sys.exit(main())
