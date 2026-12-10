# Systemic remediation reviewed-capture spool (custodian)

Administrator-owned sidecar for **FND-143** validated attachments. The API **reads** only; publishing is out of band.

## File

- **Section:** `InfraEvidence:SystemicRemediationReviewedCapture`
- **Path:** `{SpoolRoot}/{tenant}/{workspace}/{project}/{project}.systemic-remediation-capture.json`
- **Envelope:** same signed operational spool envelope as reviewed portfolio workbench (`OperationalRouteEvidenceEnvelope`).

## Payload

Purpose: `archlucid.infra-evidence.systemic-remediation-reviewed-capture`

```json
{
  "purpose": "archlucid.infra-evidence.systemic-remediation-reviewed-capture",
  "schemaVersion": 1,
  "issuedAt": "2026-12-09T15:00:00Z",
  "actorKeys": ["delegated-actor-id"],
  "runId": "<architecture-run-guid>",
  "attachment": { }
}
```

`attachment` must match `SystemicRemediationReviewedCaptureAttachment` for the run and pass `POST …/validate`.

## Read behavior

- Delegated JWT actor must appear in `actorKeys`.
- Advisory GET overlays spool attachment when digest validates (`reviewedCaptureAttachmentFromSpool`).
- Portfolio compare may include the same attachment body; mismatch fails closed.

## Not authorized

- No HTTP publish endpoint in product code.
- Spool write does not authorize remediation execution or portfolio rollout.

## Mint automation (FND-143 slice 10)

After `POST …/systemic-remediation-reviewed-capture-attachment/validate` succeeds, a custodian signs and writes the sidecar with:

```bash
python3 scripts/assurance/mint_systemic_remediation_reviewed_capture_spool.py \
  --spool-root /absolute/spool/root \
  --tenant-id <tenant-guid> --workspace-id <workspace-guid> --project-id <project-guid> \
  --run-id <architecture-run-guid> \
  --key-id <configured-key-id> \
  --private-key-pem /path/to/custodian-p256.pem \
  --actor-key 'jwt:<issuer-guid>:<subject-guid>' \
  --attachment-json /path/to/validated-attachment.json
```

Use `--dry-run` to print the envelope path and JSON without writing. The writer must still hold the private key and an administrator-approved spool root; the script does not bypass API digest validation during compare.

CI exercises a Python mint → `SignedSystemicRemediationReviewedCaptureSource` round-trip via `scripts/ci/tests/test_fnd143_mint_csharp_round_trip.py` on the FND-145 systemic remediation workflow.