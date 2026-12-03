"""Scoped, synthetic check for bounded recollection. Does not fetch any live evidence."""

from dataclasses import dataclass
from itertools import islice
from typing import Iterable


@dataclass(frozen=True)
class Sample:
    scope: str
    dependency: str
    before_epoch: int | None
    after_epoch: int | None
    state: str | None


@dataclass(frozen=True)
class Result:
    decision: str
    attempts: int
    state: str | None


def recollect(scope: str, dependency: str, attempts: Iterable[Sample], *, maximum: int) -> Result:
    """Accept a complete, exact-scope observation only inside one change epoch."""
    if not scope or not dependency or type(maximum) is not int or maximum < 1:
        raise ValueError(
            "scoped recollection requires a non-empty scope, a dependency, and an attempt budget "
            "where maximum is an int >= 1"
        )
    count = 0
    for count, row in enumerate(islice(attempts, maximum), 1):
        if ((row.scope, row.dependency) == (scope, dependency)
                and type(row.before_epoch) is int and row.before_epoch >= 0
                and row.before_epoch == row.after_epoch and type(row.after_epoch) is int
                and row.state in ("present", "absent")):
            return Result("observed", count, row.state)
    return Result("unknown", count, None)
