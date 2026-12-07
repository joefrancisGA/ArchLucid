#!/usr/bin/env python3
"""Count today's al-bug-crockpot launch artifacts (fallback when Actions cache markers are missing)."""

from __future__ import annotations

import json
import os
import subprocess
import sys


def tally_launch_artifacts(*, today: str, prefix: str, repo: str, max_pages: int = 3) -> dict[str, int | str]:
    count = 0
    newest = ""
    page = 1

    while page <= max_pages:
        proc = subprocess.run(
            ["gh", "api", f"repos/{repo}/actions/artifacts?per_page=100&page={page}"],
            check=False,
            capture_output=True,
            text=True,
        )

        if proc.returncode != 0:
            break

        artifacts = (json.loads(proc.stdout or "{}").get("artifacts") or [])

        if not artifacts:
            break

        saw_today_or_newer = False

        for artifact in artifacts:
            if artifact.get("expired"):
                continue

            created = artifact.get("created_at") or ""
            day = created[:10]

            if day > today:
                saw_today_or_newer = True
                continue

            if day < today:
                continue

            saw_today_or_newer = True
            name = artifact.get("name") or ""

            if name.startswith(prefix):
                count += 1

                if created > newest:
                    newest = created

        # API is newest-first: once a full page has nothing from today/future, older pages cannot help.
        if not saw_today_or_newer or len(artifacts) < 100:
            break

        page += 1

    return {"count": count, "newest": newest}


def main() -> int:
    today = os.environ.get("TODAY", "").strip()
    prefix = os.environ.get("PREFIX", "").strip()
    repo = os.environ.get("GITHUB_REPOSITORY", "").strip()

    if not today or not prefix or not repo:
        print("TODAY, PREFIX, and GITHUB_REPOSITORY are required", file=sys.stderr)
        return 2

    result = tally_launch_artifacts(today=today, prefix=prefix, repo=repo)
    print(json.dumps(result))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())