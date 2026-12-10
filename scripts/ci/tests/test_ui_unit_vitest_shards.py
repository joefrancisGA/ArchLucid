"""CI guard: ui_unit_vitest_shards.json partitions archlucid-ui Vitest unit tests."""

from __future__ import annotations

import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]
CI_ROOT = REPO_ROOT / "scripts" / "ci"
sys.path.insert(0, str(CI_ROOT))

import ui_unit_vitest_inventory as inventory  # noqa: E402

MANIFEST = CI_ROOT / "ui_unit_vitest_shards.json"


def test_ui_unit_vitest_shards_manifest_has_expected_ids() -> None:
    shard_paths = inventory.load_shard_paths(MANIFEST)
    assert set(shard_paths) == {
        "lib",
        "components",
        "app-operator-a",
        "app-operator-b",
        "app-operator-c",
        "app-operator-d",
        "app-operator-e",
        "app-marketing",
        "surface",
    }


def test_ui_unit_vitest_shards_partition_all_unit_tests() -> None:
    inventory.verify_shard_partition(MANIFEST)
