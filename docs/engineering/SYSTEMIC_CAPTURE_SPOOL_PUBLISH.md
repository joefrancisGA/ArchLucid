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