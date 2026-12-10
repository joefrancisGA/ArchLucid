> **Scope:** Contributor-reference engineering closeout for **FND-180** verification-provenance boundaries on `main`. Not buyer copy. Live human adjudication and any new independent-model producer stay on GTM.

# FND-180 — engineering closeout (2026-12-09)

**Status:** Engineering tracking **closed** for the versioned `FindingVerificationProvenance` contract, scoped deterministic inventory receipts, publisher graph-reference self-checks, report/export anti-masquerade, internal independent-model join, audit evidence ZIP boundaries, and focused regression tests. Remainders are **G-ASSURANCE-06** (human adjudication), **G-ASSURANCE-47** (authorized independent-model producer and public join), and **G-OPS-30** (Arc release evidence including the FND-180 boundary step on a selected SHA).

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Versioned provenance contract (`SelfCheck`, `IndependentModel`, `DeterministicEvidence`, `HumanAdjudication`) | [`FindingVerificationProvenance.cs`](../../ArchLucid.Contracts/Findings/FindingVerificationProvenance.cs) |
| Report join, stored-json rejection, format labels | [`FindingVerificationReportProvenance.cs`](../../ArchLucid.Application/Findings/FindingVerification/FindingVerificationReportProvenance.cs) |
| Public API export (no caller-supplied independent receipt) | [`FindingVerificationReportExportApplicationService.cs`](../../ArchLucid.Application/Findings/FindingVerification/FindingVerificationReportExportApplicationService.cs), [`FindingVerificationController.Export.cs`](../../ArchLucid.Api/Controllers/Findings/FindingVerificationController.Export.cs) |
| Internal independent assessment join + receipt validation | [`IndependentFindingVerificationReceipt.cs`](../../ArchLucid.Application/Findings/IndependentFindingVerificationReceipt.cs), [`ExportMarkdownWithIndependentAssessmentAsync`](../../ArchLucid.Application/Findings/FindingVerification/FindingVerificationReportExportApplicationService.cs) |
| Authority publisher self-check before immutable publication | [`AuthorityFindingGraphSelfCheck.cs`](../../ArchLucid.Application/Findings/AuthorityFindingGraphSelfCheck.cs) |
| Audit ZIP: independent deterministic inventory receipts only | [producer trace](FND180_AUDIT_ZIP_PRODUCER_TRACE.md), [`AuditEvidencePackageProjectionBuilder.cs`](../../ArchLucid.Application/InfraEvidence/AuditEvidence/AuditEvidencePackageProjectionBuilder.cs) |
| FND-071 inventory deterministic receipts (predecessor slice) | [FND-071 verified closeout](../architecture/FND071_INVENTORY_VERIFICATION_PROVENANCE.md#verified-closeout-and-open-scope) |
| Arc CI gate (when API Release build succeeds) | [pr-arc-release-evidence](../../.github/workflows/pr-arc-release-evidence.yml) step **Verify the FND-180 report provenance boundary** |

## Focused regression (Application.Tests, Release)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~FindingVerificationReportExportApplicationServiceTests|FullyQualifiedName~FindingVerificationProvenanceExportTests|FullyQualifiedName~FindingVerificationReportIndependentAssessmentTests|FullyQualifiedName~AuthorityFindingGraphSelfCheckTests|FullyQualifiedName~IndependentFindingVerificationReceiptTests'
```

On `cursor/fnd-180-closeout-2916` (2026-12-09 ET), `FindingVerificationReportExportApplicationServiceTests` alone reported **22 passed, 0 failed** locally after Release build.

## Explicitly not closed in engineering (GTM)

| Remainder | Tracking | Why not engineering |
| --- | --- | --- |
| First authorized **human adjudication** with qualifying regression export | **[G-ASSURANCE-06](../go-to-market/GTM_BACKLOG.md)** | Requires material case, custodian, and two independent human reviewers ([FND-080 workflow](../assurance/FND080_FINDING_ADJUDICATION.md)). Tooling shipped; no completed human review exists in-repo. |
| Bounded **independent-model** producer beyond internal join; public/UI join authorization | **[G-ASSURANCE-47](../go-to-market/GTM_BACKLOG.md)** | Topology dual-pass consensus is **not** an `IndependentModel` producer ([trace disposition](FND180_AUDIT_ZIP_PRODUCER_TRACE.md#candidate-independent-model-producer--topology-consensus)). A new producer needs owner-approved scope, negative controls, and a separate engineering batch. |
| Green **Arc release evidence** on a selected SHA with FND-180 boundary TRX (not skipped) | **[G-OPS-30](../go-to-market/GTM_BACKLOG.md)** | Hosted proof depends on owner-selected release revision and a successful API Release build (see [RELEASE_BLOCKERS](../runbooks/RELEASE_BLOCKERS.md)). A skipped Arc step is not a pass. |

No production claim that findings were independently model-verified or human-adjudicated is authorized by this closeout. Enum labels, agreement scores, and report text alone do not establish provenance.

## Commands referenced by Arc (hosted)

When `steps.api` succeeds on `pr-arc-release-evidence`, the workflow runs:

```bash
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj --no-build -c Release \
  --filter 'FullyQualifiedName~FindingVerificationReportExportApplicationServiceTests' \
  --logger 'trx;LogFileName=fnd180-report-boundary.trx' --results-directory "$results"
python3 scripts/ci/verify_arc_release_trx.py "$results/fnd180-report-boundary.trx" \
  'scenario: "self-check":1' 'scenario: "unbound-human-review":1'
```

Retain the run URL and artifact digest under **G-OPS-30** when closing a release candidate.