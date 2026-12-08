#!/usr/bin/env python3
"""Analyze an Azure extractor package for Foundry project/agent ARM visibility (FND-192 lab capture)."""
from __future__ import annotations

import argparse
import hashlib
import json
import sys
import zipfile
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

FOUNDRY_TYPE_PREFIX = "microsoft.cognitiveservices/accounts/"
FOUNDRY_CHILD_MARKERS = (
    "/projects",
    "/projects/",
)


@dataclass(frozen=True)
class FoundryResourceHit:
    resource_id: str
    resource_type: str
    name: str | None


def _read_zip_text(archive: zipfile.ZipFile, entry_name: str) -> str | None:
    try:
        with archive.open(entry_name) as handle:
            return handle.read().decode("utf-8")
    except KeyError:
        return None


def _load_resources(resources_json: str) -> list[dict[str, Any]]:
    root = json.loads(resources_json)
    if not isinstance(root, list):
        raise ValueError("resources.json root must be a JSON array.")
    return [row for row in root if isinstance(row, dict)]


def _row_resource_type(row: dict[str, Any]) -> str:
    for key in ("resourceType", "type"):
        value = row.get(key)
        if isinstance(value, str) and value.strip():
            return value.strip()
    return ""


def _row_resource_id(row: dict[str, Any]) -> str:
    for key in ("resourceId", "id"):
        value = row.get(key)
        if isinstance(value, str) and value.strip():
            return value.strip()
    return ""


def _is_foundry_child_hit(resource_type: str, resource_id: str) -> bool:
    type_lower = resource_type.lower()
    id_lower = resource_id.lower()
    if not type_lower.startswith(FOUNDRY_TYPE_PREFIX):
        return False
    if type_lower == "microsoft.cognitiveservices/accounts":
        return False
    if "/projects" in type_lower or "/projects" in id_lower:
        return True
    return False


def _collect_foundry_hits(resources: list[dict[str, Any]]) -> list[FoundryResourceHit]:
    hits: list[FoundryResourceHit] = []
    seen: set[str] = set()

    for row in resources:
        resource_type = _row_resource_type(row)
        resource_id = _row_resource_id(row)
        if not resource_type or not resource_id:
            continue

        if not _is_foundry_child_hit(resource_type, resource_id):
            continue

        if resource_id in seen:
            continue

        seen.add(resource_id)
        name_value = row.get("name")
        name = name_value.strip() if isinstance(name_value, str) else None
        hits.append(
            FoundryResourceHit(
                resource_id=resource_id,
                resource_type=resource_type,
                name=name,
            ),
        )

    return sorted(hits, key=lambda item: item.resource_id.lower())


def _document_has_tool_controls(document_text: str) -> bool:
    lowered = document_text.lower()
    return "toolcontrols" in lowered or "allowedtools" in lowered or "serverurl" in lowered


def _analyze_forensic_documents(
    forensic_json: str | None,
    archive: zipfile.ZipFile | None,
    package_dir: Path | None,
    foundry_ids: set[str],
) -> dict[str, Any]:
    by_resource_id: dict[str, dict[str, Any]] = {}
    if not forensic_json:
        return {
            "entry_present": False,
            "documents_with_tool_controls": [],
            "matched_foundry_resources": [],
        }

    documents = json.loads(forensic_json)
    if not isinstance(documents, list):
        raise ValueError("arm-resource-documents.json root must be a JSON array.")

    for item in documents:
        if not isinstance(item, dict):
            continue

        resource_id = item.get("resourceId") or item.get("resource_id")
        if not isinstance(resource_id, str):
            continue

        resource_id = resource_id.strip()
        if resource_id not in foundry_ids:
            continue

        document_body = item.get("document")
        spill_entry = item.get("packageSpillEntry") or item.get("package_spill_entry")
        status = item.get("status")

        resolved_document = ""
        if isinstance(document_body, str) and document_body.strip():
            resolved_document = document_body
        elif isinstance(spill_entry, str) and spill_entry.strip():
            if archive is not None:
                spilled = _read_zip_text(archive, spill_entry.strip())
                resolved_document = spilled or ""
            elif package_dir is not None:
                spill_path = package_dir / spill_entry.strip()
                if spill_path.is_file():
                    resolved_document = spill_path.read_text(encoding="utf-8")

        has_tool_controls = _document_has_tool_controls(resolved_document) if resolved_document else False
        by_resource_id[resource_id] = {
            "status": status,
            "has_inline_document": bool(document_body),
            "has_spill_entry": bool(spill_entry),
            "has_tool_controls_markers": has_tool_controls,
        }

    with_tool_controls = sorted(
        resource_id
        for resource_id, meta in by_resource_id.items()
        if meta.get("has_tool_controls_markers")
    )

    return {
        "entry_present": True,
        "documents_with_tool_controls": with_tool_controls,
        "matched_foundry_resources": by_resource_id,
    }


def _sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def analyze_package(
    *,
    package_zip: Path | None,
    package_dir: Path | None,
) -> dict[str, Any]:
    archive: zipfile.ZipFile | None = None
    resources_text: str | None = None
    forensic_text: str | None = None
    package_sha256: str | None = None

    if package_zip is not None:
        package_sha256 = _sha256_file(package_zip)
        archive = zipfile.ZipFile(package_zip)
        resources_text = _read_zip_text(archive, "resources.json")
        forensic_text = _read_zip_text(archive, "arm-resource-documents.json")
    elif package_dir is not None:
        resources_path = package_dir / "resources.json"
        forensic_path = package_dir / "arm-resource-documents.json"
        if resources_path.is_file():
            resources_text = resources_path.read_text(encoding="utf-8")
        if forensic_path.is_file():
            forensic_text = forensic_path.read_text(encoding="utf-8")
    else:
        raise ValueError("Provide --package-zip or --package-dir.")

    if resources_text is None:
        raise FileNotFoundError("resources.json not found in package.")

    resources = _load_resources(resources_text)
    foundry_hits = _collect_foundry_hits(resources)
    foundry_ids = {hit.resource_id for hit in foundry_hits}
    forensic = _analyze_forensic_documents(
        forensic_text,
        archive,
        package_dir,
        foundry_ids,
    )

    if archive is not None:
        archive.close()

    includes_project_type = any(
        "microsoft.cognitiveservices/accounts/projects" in hit.resource_type.lower()
        for hit in foundry_hits
    )

    forensic_tool_controls: str
    if not foundry_hits:
        forensic_tool_controls = "not_applicable"
    elif forensic["documents_with_tool_controls"]:
        forensic_tool_controls = "yes"
    elif forensic["entry_present"]:
        forensic_tool_controls = "no"
    else:
        forensic_tool_controls = "not_applicable"

    capture_utc = datetime.now(timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z")

    return {
        "schema": "archlucid.fnd192-foundry-lab-capture.v1",
        "captureUtc": capture_utc,
        "packageSha256": package_sha256,
        "resourcesJsonIncludesFoundryChild": bool(foundry_hits),
        "resourcesJsonIncludesProjectType": includes_project_type,
        "foundryResourceHits": [
            {
                "resourceId": hit.resource_id,
                "resourceType": hit.resource_type,
                "name": hit.name,
            }
            for hit in foundry_hits
        ],
        "forensicArmResourceDocuments": forensic,
        "recordTemplate": {
            "captureUtc": capture_utc,
            "subscriptionId": "",
            "foundryAccountResourceId": "",
            "projectResourceIds": [hit.resource_id for hit in foundry_hits if "/projects/" in hit.resource_id.lower()],
            "resourcesJsonIncludesProjectType": "yes" if includes_project_type else "no",
            "forensicJsonIncludesToolControls": forensic_tool_controls,
            "readerGetProject": "",
            "notes": "",
        },
        "companionFndTrigger": includes_project_type or bool(foundry_hits),
    }


def _parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument("--package-zip", type=Path, help="Path to Azure extractor ZIP package.")
    source.add_argument("--package-dir", type=Path, help="Directory containing extracted package entries.")
    parser.add_argument(
        "--output",
        type=Path,
        help="Write JSON report to this path (default: stdout).",
    )
    return parser.parse_args()


def main() -> int:
    args = _parse_args()
    report = analyze_package(package_zip=args.package_zip, package_dir=args.package_dir)
    payload = json.dumps(report, indent=2, sort_keys=True) + "\n"

    if args.output is not None:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(payload, encoding="utf-8")
    else:
        sys.stdout.write(payload)

    return 0


if __name__ == "__main__":
    raise SystemExit(main())