# FND-199 engineering closeout — hosting mode Terraform leaves

**Backlog:** FND-199 (Medium 2.0 modular deployment foundations)  
**Review:** [`docs/architecture/MODULAR_DEPLOYMENT_REVIEW.md`](../architecture/MODULAR_DEPLOYMENT_REVIEW.md)  
**ADR:** 0104 (in-tenant SecureNow hosting mode)

## Delivered scope

- Machine-readable declaration `docs/architecture/data/hosting-mode-terraform-leaves.v1.json` for **ArchLucidHosted** and **InTenant** (required and optional leaves, composition roots, in-tenant forbidden hosted-only leaves, hosted container-app image `ignore_changes` policy).
- Embedded catalog and validators in `ArchLucid.Core.Hosting` for Terraform plan roots and host configuration bindings.
- Host fail-fast rules: `SecureNowHostingConfigurationRules`, `HostingModeTerraformLeafBindingRules` (wired into `ArchLucidConfigurationRules`).
- `infra/apply-saas.ps1` invokes the plan guard before hosted multi-root validate/plan (`ARCHLUCID_TERRAFORM_HOSTING_MODE`, default `ArchLucidHosted`).
- CI: `scripts/ci/validate_hosting_mode_terraform_leaves.py`, `scripts/ci/check_fnd199_hosting_mode_terraform_leaves.sh`, workflow `.github/workflows/fnd199-hosting-mode-terraform-leaves.yml`.

## Verification

```bash
bash scripts/ci/check_fnd199_hosting_mode_terraform_leaves.sh
```

## Out of scope (unchanged)

- Collapsing Terraform leaves into one state.
- Applying Azure from this row.
- Copying `terraform-container-apps/` lifecycle policy into the in-tenant root.