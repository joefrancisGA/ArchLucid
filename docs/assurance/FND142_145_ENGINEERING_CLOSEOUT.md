# FND-142–FND-145 engineering closeout — systemic cause through durable remediation assurance

**Status:** Engineering **closed** for delivered slices below (2026-12-09).

## FND-142 (slice 4)

- Bounded counterfactual marker `counterfactual.sharedCauseUniqueness` on `SystemicRootCauseCausalVerifier`.
- Cut-point promotion eligibility and human-review override flags on `SystemicRootCauseCandidate`.

## FND-143 (slice 2)

- `SystemicRootCauseRemediationPortfolioBinder` binds reviewed `RemediationPortfolioProposal` causes/actions to layer options.
- `ISystemicRootCauseRemediationPortfolioBindingSource` (default null) for workbench-attested proposals per run.

## FND-144

- `DeploymentProvenanceDurableRemediationEvaluator` and read API `GET /v1/architecture/reviews/{runId}/systemic-root-cause-durable-remediation`.
- Per-instance milestones: `sourceCorrected` → `deployed` → `verified` (four-reality drift aware).

## FND-145

- Existing offline oracle [`FND145_SYSTEMIC_REMEDIATION.md`](FND145_SYSTEMIC_REMEDIATION.md) plus in-process pipeline receipt test `Fnd145SystemicPipelineProductReceiptTests`.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SystemicRootCause|FullyQualifiedName~Fnd145|FullyQualifiedName~SystemicRemediationPortfolioAssurance'
python3 -m unittest discover -s scripts/ci/tests -p test_evaluate_systemic_remediation.py -v
```

## Out of scope (long-form intent)

- FND-147 human adjudication store and cut-point promotion execution
- Live Terraform apply/deploy/runtime collection pipelines
- Automatic portfolio proposal discovery without reviewed workbench attestation
- Full-repository negative-control worlds beyond pinned FND-145 fixtures