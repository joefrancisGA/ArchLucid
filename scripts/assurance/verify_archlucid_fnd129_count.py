#!/usr/bin/env python3
"""Offline black-box checks for the FND-129 count-only producer."""

import argparse
import copy
from pathlib import Path
import subprocess

import compare_fnd129_count_receipts as comparison
import paired_engine_evaluation as wire

EXPECTED = {
    comparison.WORLD: [0, 0, 1, 0, 0],
    comparison.GRADUAL: [0, 1, 2, 3, 4, 5, 6],
}


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def verify(args):
    raw = args.request.read_bytes()
    request = wire.decode(raw, "count request")
    days, _ = comparison.WORLD_SHAPES[args.world]
    expected = EXPECTED[args.world]
    gradual = args.world == comparison.GRADUAL

    def invoke(payload, pin=args.suite_sha256):
        return subprocess.run(
            [args.dotnet, str(args.assembly), pin, args.product, args.world], input=payload,
            stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=15, check=False,
        )

    def counts(result, payload):
        require(result.returncode == 0, f"Producer failed: {result.stderr.decode(errors='replace')}")
        receipt = wire.decode(result.stdout, "count receipt")
        require(set(receipt) == {
            "schemaVersion", "scope", "product", "worldId", "metric",
            "releaseSha", "suiteSha256", "requestSha256", "checkpoints",
        }, "Unexpected count receipt shape")
        require(receipt["schemaVersion"] == 1 and receipt["product"] == args.product
                and receipt["scope"] == request["scope"] and receipt["worldId"] == args.world
                and receipt["metric"] == "distinct-modeled-asset-count", "Unexpected count semantics")
        require(receipt["releaseSha"] == request["releaseSha"] and receipt["suiteSha256"] == args.suite_sha256
                and receipt["requestSha256"] == wire.sha(payload), "Incorrect receipt pins")
        require(all(set(frame) == {"day", "distinctModeledAssetCount"} for frame in receipt["checkpoints"])
                and [frame["day"] for frame in receipt["checkpoints"]] == list(days),
                "Unexpected checkpoint shape or order")
        return [frame["distinctModeledAssetCount"] for frame in receipt["checkpoints"]]

    def selected(doc):
        return next(world for world in doc["worlds"] if world["id"] == args.world)

    def frames(doc):
        return selected(doc)["checkpoints"]

    def changed(edit):
        doc = copy.deepcopy(request)
        edit(doc)
        return wire.canonical(doc)

    first = invoke(raw)
    require(counts(first, raw) == expected, "The checkpoints did not match the independent asset counts")
    second = invoke(raw)
    require(second.returncode == 0 and second.stdout == first.stdout, "Receipt bytes are not deterministic")
    if gradual:
        # b enables a second route to a, as well as the first route to b. Removing b
        # must remove only b from the count, not a or two units of supporting paths.
        different = changed(lambda doc: frames(doc)[2]["deliveries"][0].update(present=False))
        require(counts(invoke(different), different) == [0, 1, 1, 2, 3, 4, 5],
                "Removing b did not remove exactly one modeled asset")
        without_a = changed(lambda doc: frames(doc)[1]["deliveries"][0].update(present=False))
        require(counts(invoke(without_a), without_a) == [0, 0, 1, 2, 3, 4, 5],
                "An incomplete alternate path resurrected a")
    else:
        different = changed(lambda doc: frames(doc)[2]["reconciliation"]["present"].remove("route"))
        require(counts(invoke(different), different) == [0, 0, 0, 0, 0],
                "Changed inventory did not change the count")
    reweighted = changed(lambda doc: selected(doc)["exposures"][0].update(weight=999))
    require(counts(invoke(reweighted), reweighted) == expected, "The asset count used the fixture's weight")

    wrong_pin = ("0" if args.suite_sha256.startswith("1") else "1") * 64
    wrong_commit = ("0" if request["releaseSha"].startswith("1") else "1") * 40
    other_product = "SecureNow" if args.product == "ArchLucid" else "ArchLucid"
    probes = [
        ("product mismatch", changed(lambda doc: doc.update(product=other_product)), args.suite_sha256),
        ("suite pin mismatch", raw, wrong_pin),
        ("build revision mismatch", changed(lambda doc: doc.update(releaseSha=wrong_commit)), args.suite_sha256),
        ("injected expectations", changed(lambda doc: frames(doc)[2].update(expected={"score": 12})), args.suite_sha256),
        ("incomplete evidence", changed(lambda doc: frames(doc)[2].update(coverage=False)), args.suite_sha256),
        ("missing checkpoint", changed(lambda doc: frames(doc).pop()), args.suite_sha256),
    ]
    if gradual:
        probes += [
            ("out-of-order checkpoint", changed(lambda doc: frames(doc)[2].update(day=30)), args.suite_sha256),
            ("unreconciled delivery gap", changed(lambda doc: frames(doc)[1]["deliveries"].clear()), args.suite_sha256),
            ("unsupported path", changed(lambda doc: selected(doc)["exposures"][0]["paths"][1].pop()), args.suite_sha256),
        ]
    else:
        probes += [
            ("unreconciled delivery gap", changed(lambda doc: frames(doc)[2].update(reconciliation=None)), args.suite_sha256),
            ("stale watermark", changed(lambda doc: frames(doc)[4]["reconciliation"].update(throughSequence=1)),
             args.suite_sha256),
            ("conflicting duplicate", changed(lambda doc: frames(doc)[1]["deliveries"][1].update(present=False)),
             args.suite_sha256),
        ]
    for name, payload, pin in probes:
        result = invoke(payload, pin)
        require(result.returncode == 2 and not result.stdout, f"Invalid input was not rejected without a receipt: {name}")
    print(f"Passed {5 if gradual else 4} positive checks and {len(probes)} rejection checks.")
    if args.receipt:
        with args.receipt.open("xb") as output:
            output.write(first.stdout)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--assembly", required=True, type=Path)
    parser.add_argument("--request", required=True, type=Path)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--product", choices=sorted(wire.PRODUCTS), default="ArchLucid")
    parser.add_argument("--world", choices=comparison.WORLD_SHAPES, default=comparison.WORLD)
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--receipt", type=Path, help="Retain the verified receipt in a new file")
    verify(parser.parse_args())
