> **Scope:** Engineering closeout for the FND-007 remediation proposal schema. This document does not add an IE-13 execution path.

# FND-007 engineering closeout

**Closed:** 2026-12-10  
**Scope:** Typed remediation proposal JSON Schema, catalog, and contract tests only.

## Delivered

- [ADR 0113](../architecture/adrs/0113-fnd-007-remediation-proposal.md) (**Accepted**).
- `schemas/remediation/proposal/1.0.0.schema.json` and [`catalog.json`](../../schemas/remediation/catalog.json).
- `scripts/tests/test_fnd007_remediation_proposal.py` and `.github/workflows/fnd007-remediation-proposal.yml` (`workflow_dispatch` only; PR and push triggers stay in `ci.yml`).

## Not claimed

- Mapping onto IE-13 remediation instances or pattern DTOs.
- Authorization, approval, or execution of a proposed change.
- Customer Azure mutation, Terraform apply, or ARM writes.
- Linking proposals to FND-008 verification outcomes or FND-009 audit correlation.

## Follow-up

DTO adapters and lifecycle tests belong in a later authorized slice. FND-008 remains the separate verification-outcome schema row.
