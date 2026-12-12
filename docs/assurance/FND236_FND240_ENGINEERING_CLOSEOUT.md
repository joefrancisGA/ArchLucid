> **Scope:** Engineering closeout for **FND-236**, **FND-237**, **FND-239**, and **FND-240** on `master`.

# FND-236 / FND-237 / FND-239 / FND-240 — engineering closeout

**Closed:** 2026-12-12.

| ID | Outcome |
| --- | --- |
| **FND-236** | `ArchLucid:ContentSafety:AuthenticationMode=ManagedIdentity` and `AzureOpenAI:AuthenticationMode=ManagedIdentity` register Entra-backed clients. ApiKey path unchanged for tenant-owned keys. |
| **FND-237** | Platform Terraform sets `local_auth_enabled = false` on cognitive accounts it creates; search create-mode sets `local_authentication_enabled = false` in `infra/terraform/prod/main.tf`. Brownfield accounts remain operator-verified. |
| **FND-239** | Decision record: [`architecture/FND239_CODING_AGENT_DELIVERY_CONTROLS_DECISION.md`](../architecture/FND239_CODING_AGENT_DELIVERY_CONTROLS_DECISION.md). |
| **FND-240** | Contributor/Owner on AI accounts derives list-keys control-to-data edges when `disableLocalAuth` allows; expander collects the property. |

## Verification

| Check | Command / evidence |
| --- | --- |
| Core conversion tests | `dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj --filter FullyQualifiedName~AzureInventoryControlToDataConversionResolverTests` |
| Materializer regression | `dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj --filter FullyQualifiedName~Materialize_contributor_on_cognitive_account` |
| Content Safety MI composition | `dotnet test ArchLucid.Host.Composition.Tests/ArchLucid.Host.Composition.Tests.csproj --filter FullyQualifiedName~managed_identity_configured` |
| Buyer claim guard (**item #6**) | `python3 scripts/ci/check_buyer_claim_drift.py` — blocks new competitive **ahead** claims in allowlisted buyer docs |
| FND-240 smoke | `python3 scripts/tests/test_fnd240_ai_account_key_conversion_smoke.py` |
| FND-238 smoke | `python3 scripts/tests/test_fnd238_platform_llm_threat_self_assessment_smoke.py` |
| CI path lane | `.github/workflows/ci.yml` job `fnd240-platform-ai-hardening` |

## Not verified on this closeout

- Live Terraform apply against a subscription.
- End-to-end batch job against Azure OpenAI with managed identity on a deployed host.
- Branch protection JSON export (**FND-239** notes the gap).

## Residual

- **FND-238** closed separately: [`FND238_ENGINEERING_CLOSEOUT.md`](FND238_ENGINEERING_CLOSEOUT.md).