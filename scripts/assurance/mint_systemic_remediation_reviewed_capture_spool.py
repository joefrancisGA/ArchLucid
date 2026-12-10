#!/usr/bin/env python3
"""Mint a signed systemic-remediation reviewed-capture spool file (FND-143 custodian).

Administrator-owned only: signs with a local P-256 private key and writes the
OperationalRouteEvidenceEnvelope sidecar documented in docs/engineering/SYSTEMIC_CAPTURE_SPOOL_PUBLISH.md.
Does not call the ArchLucid API and does not authorize execution.
"""

from __future__ import annotations

import argparse
import base64
import json
import sys
import uuid
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import ec
from cryptography.hazmat.primitives.asymmetric.utils import decode_dss_signature

PURPOSE = "archlucid.infra-evidence.systemic-remediation-reviewed-capture"
SPOOL_SUFFIX = ".systemic-remediation-capture.json"
SCHEMA_VERSION = 1
MAX_ACTOR_KEYS = 64


def _utc_now() -> datetime:
    return datetime.now(timezone.utc)


def _format_issued_at(value: datetime) -> str:
    if value.tzinfo is None:
        raise ValueError("issuedAt must include a timezone")
    normalized = value.astimezone(timezone.utc)
    return normalized.isoformat().replace("+00:00", "Z")


def _load_attachment(path: Path) -> dict[str, Any]:
    raw = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(raw, dict):
        raise ValueError("attachment JSON must be an object")
    return raw


def _canonical_attestation_bytes(attestation: dict[str, Any]) -> bytes:
    # Match SignedReviewedOperationalPlanSource.Wire: camelCase, no insignificant whitespace.
    return json.dumps(attestation, separators=(",", ":"), ensure_ascii=False).encode("utf-8")


def _sign_p1363(private_key: ec.EllipticCurvePrivateKey, payload: bytes) -> bytes:
    der = private_key.sign(payload, ec.ECDSA(hashes.SHA256()))
    r, s = decode_dss_signature(der)
    return r.to_bytes(32, "big") + s.to_bytes(32, "big")


def _spool_path(spool_root: Path, tenant: uuid.UUID, workspace: uuid.UUID, project: uuid.UUID) -> Path:
    return (
        spool_root
        / tenant.hex
        / workspace.hex
        / project.hex
        / f"{project.hex}{SPOOL_SUFFIX}"
    )


@dataclass(frozen=True)
class MintRequest:
    spool_root: Path
    tenant_id: uuid.UUID
    workspace_id: uuid.UUID
    project_id: uuid.UUID
    run_id: str
    key_id: str
    private_key_pem: Path
    actor_keys: list[str]
    attachment: dict[str, Any]
    issued_at: datetime
    dry_run: bool


def build_attestation(request: MintRequest) -> dict[str, Any]:
    if request.run_id != request.attachment.get("runId"):
        raise ValueError("attachment runId must match --run-id")

    issued = _format_issued_at(request.issued_at)
    actor_keys = [key.strip() for key in request.actor_keys if key and key.strip()]
    if not actor_keys:
        raise ValueError("at least one --actor-key is required")
    if len(actor_keys) > MAX_ACTOR_KEYS:
        raise ValueError(f"at most {MAX_ACTOR_KEYS} actor keys")

    return {
        "purpose": PURPOSE,
        "schemaVersion": SCHEMA_VERSION,
        "issuedAt": issued,
        "actorKeys": actor_keys,
        "runId": request.run_id,
        "attachment": request.attachment,
    }


def mint_envelope(request: MintRequest) -> tuple[dict[str, Any], Path]:
    private_key = serialization.load_pem_private_key(
        request.private_key_pem.read_bytes(),
        password=None,
    )
    if not isinstance(private_key, ec.EllipticCurvePrivateKey):
        raise ValueError("private key must be ECDSA P-256 (PEM)")

    attestation = build_attestation(request)
    payload = _canonical_attestation_bytes(attestation)
    signature = _sign_p1363(private_key, payload)

    envelope = {
        "KeyId": request.key_id,
        "Payload": base64.b64encode(payload).decode("ascii"),
        "Signature": base64.b64encode(signature).decode("ascii"),
    }
    destination = _spool_path(
        request.spool_root,
        request.tenant_id,
        request.workspace_id,
        request.project_id,
    )
    return envelope, destination


def write_envelope(destination: Path, envelope: dict[str, Any]) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)
    temp = destination.with_suffix(destination.suffix + ".tmp")
    temp.write_text(json.dumps(envelope, separators=(",", ":")), encoding="utf-8")
    temp.replace(destination)


def parse_args(argv: list[str] | None = None) -> MintRequest:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--spool-root", type=Path, required=True)
    parser.add_argument("--tenant-id", type=uuid.UUID, required=True)
    parser.add_argument("--workspace-id", type=uuid.UUID, required=True)
    parser.add_argument("--project-id", type=uuid.UUID, required=True)
    parser.add_argument("--run-id", required=True)
    parser.add_argument("--key-id", required=True)
    parser.add_argument("--private-key-pem", type=Path, required=True)
    parser.add_argument("--actor-key", action="append", dest="actor_keys", required=True)
    parser.add_argument("--attachment-json", type=Path, required=True)
    parser.add_argument(
        "--issued-at",
        default=None,
        help="UTC ISO-8601 timestamp (default: now)",
    )
    parser.add_argument("--dry-run", action="store_true")
    ns = parser.parse_args(argv)

    issued_at = _utc_now() if ns.issued_at is None else datetime.fromisoformat(ns.issued_at.replace("Z", "+00:00"))
    attachment = _load_attachment(ns.attachment_json)

    return MintRequest(
        spool_root=ns.spool_root,
        tenant_id=ns.tenant_id,
        workspace_id=ns.workspace_id,
        project_id=ns.project_id,
        run_id=ns.run_id.strip(),
        key_id=ns.key_id.strip(),
        private_key_pem=ns.private_key_pem,
        actor_keys=list(ns.actor_keys or []),
        attachment=attachment,
        issued_at=issued_at,
        dry_run=bool(ns.dry_run),
    )


def main(argv: list[str] | None = None) -> int:
    try:
        request = parse_args(argv)
        envelope, destination = mint_envelope(request)
        if request.dry_run:
            print(json.dumps({"destination": str(destination), "envelope": envelope}, indent=2))
            return 0

        write_envelope(destination, envelope)
        print(destination)
        return 0
    except (ValueError, OSError, json.JSONDecodeError) as error:
        print(f"mint failed: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())