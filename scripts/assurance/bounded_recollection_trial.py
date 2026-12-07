"""Scoped, synthetic check for bounded recollection. Does not fetch any live evidence."""

from collections import deque
from dataclasses import dataclass
from itertools import islice
from typing import Callable, Iterable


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


@dataclass(frozen=True)
class QueueResult:
    """Presence-only fair-requeue outcome. ``state`` is ``\"present\"`` or ``None`` (never ``\"absent\"``)."""

    decision: str
    attempts: int
    dequeue_order: tuple[str, ...]
    state: str | None


def recollect_presence_with_fair_requeue(
    initial_queue: Iterable[str],
    *,
    maximum: int,
    is_present: Callable[[str], bool],
) -> QueueResult:
    """Fair-requeue presence check: unstable/missing reads requeue; success only reports state ``present``."""
    if type(maximum) is not int or maximum < 1:
        raise ValueError("fair requeue presence recollection requires an attempt budget where maximum is an int >= 1")
    pending = deque(
        stripped
        for subject in initial_queue
        if (stripped := (subject.strip() if isinstance(subject, str) else ""))
    )
    if not pending:
        raise ValueError("fair requeue presence recollection requires at least one pending subject")
    order: list[str] = []
    attempts = 0
    while attempts < maximum and pending:
        subject = pending.popleft()
        attempts += 1
        order.append(subject)
        if is_present(subject):
            return QueueResult("observed", attempts, tuple(order), "present")
        pending.append(subject)
    return QueueResult("unknown", attempts, tuple(order), None)


def recollect_partial_refresh_timeline(
    scope: str,
    initial_queue: Iterable[str],
    timeline: Iterable[tuple[str, bool]],
    *,
    maximum: int,
) -> QueueResult:
    """Pinned partial-refresh presence timeline; unstable rows requeue at the tail without starving siblings."""
    if not scope:
        raise ValueError("fair requeue timeline requires a non-empty scope")
    events = deque(timeline)

    def is_present(subject: str) -> bool:
        if not events:
            return False
        expected_subject, stable = events.popleft()
        expected = expected_subject.strip() if isinstance(expected_subject, str) else ""
        if expected != subject:
            raise ValueError(
                f"timeline for scope {scope!r} expected dequeue of {expected!r}, got {subject!r}"
            )
        return stable

    return recollect_presence_with_fair_requeue(initial_queue, maximum=maximum, is_present=is_present)
