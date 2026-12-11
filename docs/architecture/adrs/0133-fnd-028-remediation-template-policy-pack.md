> **Scope:** ADR 0133 — FND-028 remediation template policy pack exchange (schema only).

# ADR 0133: FND-028 remediation templates and policy packs

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-027 defines remediation **dependency plans** with ordered steps. The active backlog row **FND-028** asks for parameterized remediation templates and policy packs for infrastructure, application, and configuration corrections.

This ADR closes **FND-028** at a read-only **template pack** exchange that declares templates, policy packs, and target bindings with parameter validation—without applying Terraform, ARM, or live configuration changes.

## Decision

Accept **`schemas/architecture/remediation-template-policy-pack/1.0.0.schema.json`**, catalog record `architecture.remediation-template-policy-pack`, and reference validation in `scripts/integration/fnd028_remediation_template_policy_pack.py`.

**Pack rules (v1.0.0):**

- `templates` declare `templateKind`, parameters, and optional `linkedPlanStepId` aligned with FND-027 steps.
- `policyPacks` group `policyRefs` and `requiredControls`.
- `templateBindings` supply `parameterValues` and `validationStatus` after reference validation.
- Documents are `readOnly=true` parameterization artifacts.

**Explicit non-decisions:** no sandboxed executor (FND-029), no autonomous controller, no production IaC apply without owner-authorized change pipelines.

## Consequences

- **Positive:** FND-028 engineering row closes at template-pack schema scope; FND-029 executor can reference valid bindings.
- **Follow-up:** Live template libraries and org-specific policy packs remain product/GTM decisions.