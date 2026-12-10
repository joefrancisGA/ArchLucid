import base64
import json
import tempfile
import unittest
import uuid
from datetime import datetime, timezone
from pathlib import Path

from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import ec
from cryptography.hazmat.primitives.asymmetric.utils import decode_dss_signature

from scripts.assurance import mint_systemic_remediation_reviewed_capture_spool as mint


def _p1363_to_der(signature: bytes) -> bytes:
    r = int.from_bytes(signature[:32], "big")
    s = int.from_bytes(signature[32:], "big")
    from cryptography.hazmat.primitives.asymmetric.utils import encode_dss_signature

    return encode_dss_signature(r, s)


class MintSystemicRemediationReviewedCaptureSpoolTests(unittest.TestCase):
    def setUp(self):
        self.private_key = ec.generate_private_key(ec.SECP256R1())
        self.temp_dir = tempfile.TemporaryDirectory()
        self.root = Path(self.temp_dir.name)
        self.pem_path = self.root / "signer.pem"
        self.pem_path.write_bytes(
            self.private_key.private_bytes(
                encoding=serialization.Encoding.PEM,
                format=serialization.PrivateFormat.PKCS8,
                encryption_algorithm=serialization.NoEncryption(),
            )
        )
        self.run_id = str(uuid.uuid4())
        self.tenant = uuid.uuid4()
        self.workspace = uuid.uuid4()
        self.project = uuid.uuid4()
        self.attachment = {
            "runId": self.run_id,
            "recommendedOptionId": "resource:fix-a",
            "inventorySnapshotId": str(uuid.uuid4()),
            "attachmentDigestSha256": "ab" * 32,
        }
        self.attachment_path = self.root / "attachment.json"
        self.attachment_path.write_text(json.dumps(self.attachment), encoding="utf-8")

    def tearDown(self):
        self.temp_dir.cleanup()

    def _request(self, **overrides):
        base = mint.MintRequest(
            spool_root=self.root / "spool",
            tenant_id=self.tenant,
            workspace_id=self.workspace,
            project_id=self.project,
            run_id=self.run_id,
            key_id="custodian-key-1",
            private_key_pem=self.pem_path,
            actor_keys=["jwt:00000000-0000-0000-0000-000000000001:00000000-0000-0000-0000-000000000002"],
            attachment=dict(self.attachment),
            issued_at=datetime(2026, 12, 9, 15, 0, tzinfo=timezone.utc),
            dry_run=False,
        )
        return mint.MintRequest(**{**base.__dict__, **overrides})

    def test_mint_writes_verifiable_envelope(self):
        envelope, destination = mint.mint_envelope(self._request())
        mint.write_envelope(destination, envelope)
        self.assertTrue(destination.is_file())

        payload = base64.b64decode(envelope["Payload"])
        signature = base64.b64decode(envelope["Signature"])
        self.assertEqual(64, len(signature))

        public_key = self.private_key.public_key()
        public_key.verify(_p1363_to_der(signature), payload, ec.ECDSA(hashes.SHA256()))

        attestation = json.loads(payload.decode("utf-8"))
        self.assertEqual(mint.PURPOSE, attestation["purpose"])
        self.assertEqual(1, attestation["schemaVersion"])
        self.assertEqual(self.run_id, attestation["runId"])
        self.assertEqual(self.attachment, attestation["attachment"])
        self.assertIn("Z", attestation["issuedAt"])

    def test_rejects_run_id_mismatch(self):
        bad = self._request(run_id=str(uuid.uuid4()))
        with self.assertRaises(ValueError):
            mint.mint_envelope(bad)

    def test_cli_dry_run(self):
        exit_code = mint.main(
            [
                "--spool-root",
                str(self.root / "spool"),
                "--tenant-id",
                str(self.tenant),
                "--workspace-id",
                str(self.workspace),
                "--project-id",
                str(self.project),
                "--run-id",
                self.run_id,
                "--key-id",
                "custodian-key-1",
                "--private-key-pem",
                str(self.pem_path),
                "--actor-key",
                "jwt:test",
                "--attachment-json",
                str(self.attachment_path),
                "--dry-run",
            ]
        )
        self.assertEqual(0, exit_code)


if __name__ == "__main__":
    unittest.main()