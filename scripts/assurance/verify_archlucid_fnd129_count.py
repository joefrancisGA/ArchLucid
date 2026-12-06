#!/usr/bin/env python3
"""Offline black-box checks for the FND-129 count-only producer."""

import argparse
import copy
from pathlib import Path
import subprocess

import paired_engine_evaluation as wire

WORLD = "loss-duplicate-late-and-negative-dependency"
EXPECTED = [0, 0, 1, 0, 0]


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def verify(args):
    raw = args.request.read_bytes()
    request = wire.decode(raw, "count request")

    def invoke(payload, pin=args.suite_sha256):
        return subprocess.run(
            [args.dotnet, str(args.assembly), pin, args.product], input=payload,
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
                and receipt["scope"] == request["scope"] and receipt["worldId"] == WORLD
                and receipt["metric"] == "distinct-modeled-asset-count", "Unexpected count semantics")
        require(receipt["releaseSha"] == request["releaseSha"] and receipt["suiteSha256"] == args.suite_sha256
                and receipt["requestSha256"] == wire.sha(payload), "Incorrect receipt pins")
        require(all(set(frame) == {"day", "distinctModeledAssetCount"} for frame in receipt["checkpoints"])
                and [frame["day"] for frame in receipt["checkpoints"]] == list(range(5)),
                "Unexpected checkpoint shape or order")
        return [frame["distinctModeledAssetCount"] for frame in receipt["checkpoints"]]

    def frames(doc):
        return next(world["checkpoints"] for world in doc["worlds"] if world["id"] == WORLD)

    def changed(edit):
        doc = copy.deepcopy(request)
        edit(doc)
        return wire.canonical(doc)

    first = invoke(raw)
    require(counts(first, raw) == EXPECTED, "The five checkpoints did not match the independent count expectations")
    second = invoke(raw)
    require(second.returncode == 0 and second.stdout == first.stdout, "Receipt bytes are not deterministic")
    different = changed(lambda doc: frames(doc)[2]["reconciliation"]["present"].remove("route"))
    require(counts(invoke(different), different) == [0, 0, 0, 0, 0], "Changed inventory did not change the count")
    reweighted = changed(lambda doc: next(world["exposures"][0] for world in doc["worlds"]
                                         if world["id"] == WORLD).update(weight=999))
    require(counts(invoke(reweighted), reweighted) == EXPECTED, "The asset count used the fixture's weight")

    wrong_pin = ("0" if args.suite_sha256.startswith("1") else "1") * 64
    wrong_commit = ("0" if request["releaseSha"].startswith("1") else "1") * 40
    other_product = "SecureNow" if args.product == "ArchLucid" else "ArchLucid"
    probes = [
        ("product mismatch", changed(lambda doc: doc.update(product=other_product)), args.suite_sha256),
        ("suite pin mismatch", raw, wrong_pin),
        ("build revision mismatch", changed(lambda doc: doc.update(releaseSha=wrong_commit)), args.suite_sha256),
        ("injected expectations", changed(lambda doc: frames(doc)[2].update(expected={"score": 12})), args.suite_sha256),
        ("incomplete evidence", changed(lambda doc: frames(doc)[2].update(coverage=False)), args.suite_sha256),
        ("unreconciled delivery gap", changed(lambda doc: frames(doc)[2].update(reconciliation=None)), args.suite_sha256),
        ("stale watermark", changed(lambda doc: frames(doc)[4]["reconciliation"].update(throughSequence=1)),
         args.suite_sha256),
        ("conflicting duplicate", changed(lambda doc: frames(doc)[1]["deliveries"][1].update(present=False)),
         args.suite_sha256),
    ]
    for name, payload, pin in probes:
        result = invoke(payload, pin)
        require(result.returncode == 2 and not result.stdout, f"Invalid input was not rejected without a receipt: {name}")
    print("Passed 4 positive checks and 8 rejection checks.")
    if args.receipt:
        with args.receipt.open("xb") as output:
            output.write(first.stdout)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--assembly", required=True, type=Path)
    parser.add_argument("--request", required=True, type=Path)
    parser.add_argument("--suite-sha256", required=True)
    parser.add_argument("--product", choices=sorted(wire.PRODUCTS), default="ArchLucid")
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--receipt", type=Path, help="Retain the verified receipt in a new file")
    verify(parser.parse_args())
