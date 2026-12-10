#!/usr/bin/env python3
"""FND-149 offline portfolio compare per-option export assurance."""

import argparse
from pathlib import Path
import sys

import evaluate_operational_impact as operations
import paired_engine_evaluation as wire
import verify_incremental_equivalence as rules

EXPORT_SCOPE = "fnd149-portfolio-compare-per-option-export"
MAX_PER_OPTION_ROWS = 12


def _validate_contingency_delta(row):
    rules.fields(row, "unavailableDependencyIds definiteNewCriticalOutages", "contingency delta")
    operations.unique_names(row["unavailableDependencyIds"], 64, "unavailableDependencyIds")
    operations.unique_names(row["definiteNewCriticalOutages"], 32, "definiteNewCriticalOutages")


def _validate_simulation(row):
    rules.fields(row, "optionId matchedContingencyDeltas evidenceGaps", "per-option contingency simulation")
    rules.require(isinstance(row["optionId"], str) and row["optionId"], "optionId required")
    deltas = rules.seq(row["matchedContingencyDeltas"], MAX_PER_OPTION_ROWS, "matchedContingencyDeltas")
    for delta in deltas:
        _validate_contingency_delta(delta)
    operations.unique_names(row["evidenceGaps"], 128, "simulation evidenceGaps")


def _validate_preview(row):
    rules.fields(row, "optionId concentrationAdvisoryGaps evidenceGaps", "per-option graph preview")
    rules.require(isinstance(row["optionId"], str) and row["optionId"], "optionId required")
    if row.get("concentrationGraphPreview") is not None:
        preview = row["concentrationGraphPreview"]
        rules.require(isinstance(preview, dict), "concentrationGraphPreview must be an object when present")
    operations.unique_names(row["concentrationAdvisoryGaps"], 128, "concentrationAdvisoryGaps")
    operations.unique_names(row["evidenceGaps"], 128, "preview evidenceGaps")


def verify_per_option_advisory_parity(document):
    advisory = set(document["advisoryGaps"])
    simulations = document["perOptionConcentrationContingencySimulations"]
    previews = document["perOptionConcentrationGraphPreviews"]

    has_sim_gap = "second_order_per_option_contingency_simulated" in advisory
    has_sim_rows = len(simulations) > 0
    rules.require(
        has_sim_gap == has_sim_rows,
        "second_order_per_option_contingency_simulated must align with perOptionConcentrationContingencySimulations")

    has_preview_gap = "second_order_per_option_concentration_preview_rerun" in advisory
    has_preview_rows = len(previews) > 0
    rules.require(
        has_preview_gap == has_preview_rows,
        "second_order_per_option_concentration_preview_rerun must align with perOptionConcentrationGraphPreviews")

    if simulations:
        operations.unique_names([row["optionId"] for row in simulations], MAX_PER_OPTION_ROWS,
                                  "per-option simulation optionId")
    if previews:
        operations.unique_names([row["optionId"] for row in previews], MAX_PER_OPTION_ROWS,
                                  "per-option preview optionId")


def validate_export(document, revision):
    rules.fields(
        document,
        "schemaVersion scope releaseSha runId secondOrderBlocksRecommendation advisoryGaps "
        "secondOrderAdvisoryGaps perOptionConcentrationContingencySimulations perOptionConcentrationGraphPreviews",
        "portfolio compare export")
    wire._version(document["schemaVersion"], "portfolio compare export")
    rules.require(document["scope"] == EXPORT_SCOPE, "wrong portfolio compare export scope")
    rules.require(document["releaseSha"] == revision, "portfolio compare export revision mismatch")
    rules.require(isinstance(document["runId"], str) and document["runId"], "runId required")
    rules.require(type(document["secondOrderBlocksRecommendation"]) is bool, "explicit block flag required")
    operations.unique_names(document["advisoryGaps"], 128, "advisoryGaps")
    operations.unique_names(document["secondOrderAdvisoryGaps"], 128, "secondOrderAdvisoryGaps")

    simulations = rules.seq(
        document["perOptionConcentrationContingencySimulations"],
        MAX_PER_OPTION_ROWS,
        "perOptionConcentrationContingencySimulations")
    for row in simulations:
        _validate_simulation(row)

    previews = rules.seq(
        document["perOptionConcentrationGraphPreviews"],
        MAX_PER_OPTION_ROWS,
        "perOptionConcentrationGraphPreviews")
    for row in previews:
        _validate_preview(row)

    verify_per_option_advisory_parity(document)

    return {
        "status": "pass",
        "scope": EXPORT_SCOPE,
        "runId": document["runId"],
        "promotionAuthorized": False,
    }


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--document", type=Path, required=True)
    parser.add_argument("--document-sha256", required=True)
    parser.add_argument("--release-sha", required=True)
    args = parser.parse_args(argv)
    try:
        document = wire.read(args.document)
        rules.exact(document, args.document_sha256, "portfolio compare export")
        result = validate_export(document, args.release_sha)
        print(wire.canonical(result).decode("ascii"))
        return 0
    except (wire.EvaluationError, OSError) as error:
        print(f"Invalid FND-149 portfolio compare export: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())