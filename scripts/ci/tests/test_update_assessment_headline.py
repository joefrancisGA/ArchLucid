"""Regression: update_assessment recomputes headline from score/weight inputs."""

from __future__ import annotations

import importlib.util
from pathlib import Path


def _load_update_assessment():
    repo_root = Path(__file__).resolve().parents[3]
    module_path = repo_root / "update_assessment.py"
    spec = importlib.util.spec_from_file_location("update_assessment", module_path)
    assert spec and spec.loader
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def test_compute_headline_pct_from_markdown_sections() -> None:
    module = _load_update_assessment()
    sample = "\n".join(
        [
            "# ArchLucid Assessment – (A) Headline Readiness: 0.00%",
            "",
            "### 1. Alpha",
            "- **Score:** 80 / 100",
            "- **Weight:** 6",
            "",
            "### 2. Beta",
            "- **Score:** 90 / 100",
            "- **Weight:** 4",
        ]
    )
    assert module.compute_headline_pct(sample) == 84.0


if __name__ == "__main__":
    test_compute_headline_pct_from_markdown_sections()
    print("test_update_assessment_headline ok")