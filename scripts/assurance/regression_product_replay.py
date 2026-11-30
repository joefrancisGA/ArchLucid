"""Replay the pinned intended-reachability product regression in a disposable .NET project."""

from __future__ import annotations

import re
import subprocess
from collections.abc import Callable
from pathlib import Path
from tempfile import TemporaryDirectory
from xml.etree import ElementTree

FIXTURE = Path(__file__).with_name("regression-evidence") / "reachability"
KEY = "inclusive-reachability-limit"
BASELINE = "1118f429d56e6cdcc06f5a0acf70289a69233e81"
CORRECTED = "6604b63a24def3d3e33a19f997f63e6a0db5f5da"
PRODUCTION = "ArchLucid.Application/InfraEvidence/SecureNowArchitect/IntendedReachabilityPathEnumerator.cs"
TEST_METHOD = (
    "ArchLucid.Application.Tests.InfraEvidence.SecureNowReferenceReachabilityOracleTests."
    "Production_accepts_qualifying_terminals_through_the_hop_limit"
)
THEORY_CASE = "(maxDepth: 1, terminalCount: 1, depthLimited: True)"
TEST_IDENTITY = TEST_METHOD + THEORY_CASE
BEHAVIOR = "A qualifying terminal at the hop limit is eligible, but no outgoing edge is followed."
FAILURE = "The one-hop terminal alpha was omitted: expected [\"alpha\"], actual []."
EXPECTED_ASSERTION = re.compile(
    r"\AAssert\.Equal\(\) Failure: Collections differ\r?\n"
    r"[^\r\n]*\r?\nExpected:[^\r\n]*\[\"alpha\"\][ \t]*\r?\n"
    r"Actual:[^\r\n]*\[\][ \t]*\Z"
)
MAX_TRX_BYTES = 2 * 1024 * 1024
TEST_TIMEOUT_SECONDS = 120


def observe_trx(path: Path, exit_code: int, revision: str) -> dict:
    try:
        if path.stat().st_size > MAX_TRX_BYTES:
            raise ValueError("product replay uncheckable: test result is oversized")
        root = ElementTree.parse(path).getroot()
    except FileNotFoundError as exc:
        raise ValueError("product replay not run: no TRX result (build or test host did not complete)") from exc
    except (OSError, ElementTree.ParseError) as exc:
        raise ValueError("product replay uncheckable: TRX result is unreadable or malformed") from exc

    summary = root.findall("./{*}ResultSummary")
    results = root.findall("./{*}Results/{*}UnitTestResult")
    if root.tag.rsplit("}", 1)[-1] != "TestRun" or len(summary) != 1:
        raise ValueError("product replay uncheckable: invalid TRX report")
    counters = summary[0].findall("./{*}Counters")
    if len(counters) != 1:
        raise ValueError("product replay uncheckable: missing or ambiguous counters")
    count = counters[0].attrib
    if count.get("executed") == "0" and all(r.get("outcome") in {"Skipped", "NotExecuted"} for r in results):
        raise ValueError("product replay not run: no test executed")
    if (len(results) != 1 or count.get("total") != "1" or count.get("executed") != "1"
            or any(count.get(key, "0") != "0" for key in (
                "aborted", "error", "timeout", "notRunnable", "notExecuted", "inconclusive",
                "disconnected", "passedButRunAborted", "inProgress", "pending",
            ))):
        raise ValueError("product replay uncheckable: expected one executed result and no infrastructure failures")
    result = results[0]
    test_id = result.get("testId")
    definitions = [
        definition for definition in root.findall("./{*}TestDefinitions/{*}UnitTest")
        if test_id and definition.get("id") == test_id
    ]
    methods = definitions[0].findall("./{*}TestMethod") if len(definitions) == 1 else []
    if (len(methods) != 1 or result.get("testName") != TEST_IDENTITY
            or f"{methods[0].get('className')}.{methods[0].get('name')}" != TEST_METHOD):
        raise ValueError("product replay uncheckable: result does not identify the pinned theory case")

    observed = {
        "revision": revision, "fixtureRevision": CORRECTED, "testIdentity": TEST_IDENTITY,
        "executedCount": 1, "exitCode": exit_code,
    }
    if exit_code == 0 and result.get("outcome") == "Passed" and (count.get("passed"), count.get("failed")) == ("1", "0"):
        return dict(observed, outcome="passed")
    if exit_code == 1 and result.get("outcome") == "Failed" and (count.get("passed"), count.get("failed")) == ("0", "1"):
        message = result.findtext("./{*}Output/{*}ErrorInfo/{*}Message") or ""
        if EXPECTED_ASSERTION.fullmatch(message.strip()):
            return dict(observed, outcome="assertion-failed", failureReason=FAILURE)
    raise ValueError("product replay uncheckable: unexpected assertion, outcome or exit status")


def source_paths() -> tuple[str, ...]:
    names = tuple((FIXTURE / "sources.txt").read_text(encoding="utf-8").splitlines())
    for name in names:
        path = Path(name)
        if not name or path.is_absolute() or ".." in path.parts or name == PRODUCTION:
            raise ValueError("product replay source path is outside the fixture allowlist")
    if not names or len(names) != len(set(names)):
        raise ValueError("product replay source list is empty or contains duplicates")
    return names


def exercise(revision: str, read_source: Callable[[str, str], bytes]) -> dict:
    # Only version-controlled, allowlisted sources enter the disposable project. Keep test/oracle
    # and support sources on the corrected pin in both runs; only the real enumerator changes.
    with TemporaryDirectory(prefix="fnd166-product-replay-") as directory:
        work = Path(directory)
        project = work / "ReachabilityReplay.csproj"
        project.write_bytes((FIXTURE / project.name).read_bytes())
        for name in source_paths():
            target = work / name
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(read_source(CORRECTED, name))
        target = work / PRODUCTION
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(read_source(revision, PRODUCTION))

        run = subprocess.run(
            ["dotnet", "test", project.name, "-c", "Release", "--disable-build-servers",
             "--filter", f"FullyQualifiedName={TEST_METHOD}&DisplayName~maxDepth: 1",
             "--results-directory", str(work / "results"), "--logger", "trx;LogFileName=case.trx"],
            cwd=work, capture_output=True, check=False, timeout=TEST_TIMEOUT_SECONDS,
        )
        return observe_trx(work / "results" / "case.trx", run.returncode, revision)
