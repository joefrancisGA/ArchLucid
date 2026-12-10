"""Parse VSTest TRX files into reconciliation-friendly execution summaries."""

from __future__ import annotations

from collections import Counter
from dataclasses import dataclass
from pathlib import Path
import xml.etree.ElementTree as ET


@dataclass(frozen=True)
class TrxTestOutcome:
    class_name: str
    method_name: str
    full_name: str
    outcome: str
    duration: str | None


@dataclass(frozen=True)
class TrxSummary:
    discovered: int
    executed: int
    passed: int
    failed: int
    skipped: int
    timed_out: int
    not_run: int
    outcomes: tuple[TrxTestOutcome, ...]

    @property
    def zero_test_success(self) -> bool:
        return self.executed == 0 and self.discovered == 0


def _local_name(tag: str) -> str:
    return tag.rsplit("}", 1)[-1]


def parse_trx_report(path: Path) -> TrxSummary:
    root = ET.parse(path).getroot()
    if _local_name(root.tag) != "TestRun":
        raise ValueError(f"{path}: not a VSTest report")

    definitions: dict[str, tuple[str, str, str]] = {}
    for definition in root.findall("./{*}TestDefinitions/{*}UnitTest"):
        method = definition.find("./{*}TestMethod")
        test_id = definition.get("id")
        if not test_id or method is None:
            raise ValueError(f"{path}: malformed unit test definition")

        class_name = method.get("className", "")
        method_name = method.get("name", "")
        name = definition.get("name") or f"{class_name}.{method_name}"
        definitions[test_id] = (class_name, method_name, name)

    outcomes: list[TrxTestOutcome] = []
    seen_ids: set[str] = set()
    counter: Counter[str] = Counter()
    for result in root.findall("./{*}Results/{*}UnitTestResult"):
        test_id = result.get("testId", "")
        if test_id in seen_ids:
            raise ValueError(f"{path}: duplicated result for test id {test_id}")

        if test_id:
            seen_ids.add(test_id)

        class_name, method_name, definition_name = definitions.get(test_id, ("", "", ""))
        outcome = result.get("outcome", "Unknown")
        test_name = result.get("testName") or definition_name
        full_name = test_name or f"{class_name}.{method_name}"
        outcomes.append(
            TrxTestOutcome(
                class_name=class_name,
                method_name=method_name,
                full_name=full_name,
                outcome=outcome,
                duration=result.get("duration"),
            )
        )
        counter[outcome] += 1

    summary = root.find("./{*}ResultSummary")
    counters = None if summary is None else summary.find("./{*}Counters")
    executed = int(counters.get("executed", "0")) if counters is not None else counter.total()
    passed = int(counters.get("passed", "0")) if counters is not None else counter.get("Passed", 0)
    failed = int(counters.get("failed", "0")) if counters is not None else counter.get("Failed", 0)
    skipped = 0
    if counters is not None:
        for key in ("notExecuted", "notRunnable", "disconnected"):
            skipped += int(counters.get(key, "0"))

    timed_out = counter.get("Timeout", 0)
    not_run = counter.get("NotExecuted", 0) + counter.get("NotRunnable", 0)
    discovered = len(definitions) if definitions else len(outcomes)

    if counters is not None and executed != counter.total() and counter.total() > 0:
        executed = counter.total()

    return TrxSummary(
        discovered=discovered,
        executed=executed,
        passed=passed,
        failed=failed,
        skipped=skipped,
        timed_out=timed_out,
        not_run=not_run,
        outcomes=tuple(outcomes),
    )