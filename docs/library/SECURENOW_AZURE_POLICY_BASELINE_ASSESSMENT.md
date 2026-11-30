> **Scope:** Contributor-reference and operator cookbook for a read-only assessment of a captured subscription extractor ZIP. This does not assign Azure Policy, enroll a scope, exempt a resource, deploy changes, or certify compliance.

# SecureNow Azure Policy baseline assessment

[Issue #8235](https://github.com/joefrancisGA/ArchLucid/issues/8235) uses the [Azure Baseline Security Mode preview initiative](https://github.com/Azure/azure-policy/blob/master/built-in-policies/policySetDefinitions/General/AzureBSM.json), published in [Microsoft Learn's built-in initiative list](https://learn.microsoft.com/en-us/azure/governance/policy/samples/built-in-initiatives). The assessment recognizes initiative `48da5be7-5507-4c72-99a3-7b74141147c1` and the individual built-ins. It makes no claims about equivalent-looking custom policies.

| Baseline setting | Resource inventory evidence sought | Published initiative member |
| --- | --- | --- |
| Storage requires secure transfer | `supportsHttpsTrafficOnly=true` (also accepts `enableHttpsTrafficOnly`) | `blockStorageAccountInsecureTransfer` |
| Storage disallows anonymous blob access | `allowBlobPublicAccess=false` | `blockStorageAccountPublicAccess` |
| Storage requires at least TLS 1.2 | `minimumTlsVersion` is TLS 1.2 or newer | `blockStorageAccountBelowMinimumTls` |
| Storage disallows Shared Key authorization | `allowSharedKeyAccess=false` | `blockStorageAccountSharedKeyAccess` |
| Key Vault disables public network access | `publicNetworkAccess=Disabled` | `blockKeyVaultPublicNetworkAccess` |
| Key Vault enables soft delete | `enableSoftDelete=true` | `blockKeyVaultWithoutSoftDelete` |
| Key Vault enables purge protection | `enablePurgeProtection=true` | `blockKeyVaultWithoutPurgeProtection` |

The [Storage](https://learn.microsoft.com/en-us/azure/storage/common/policy-reference) and [Key Vault](https://learn.microsoft.com/en-us/azure/key-vault/policy-reference) built-in indexes reference the underlying definitions. The Storage TLS built-in tests equality with the configured parameter (the initiative uses the built-in TLS 1.2 default), so an Azure Policy evaluation and the independently measured minimum-version posture deliberately remain separate. Likewise, [Key Vault networking](https://learn.microsoft.com/en-us/azure/key-vault/general/network-security) documents trusted-service bypass behavior. The setting by itself does not prove how a specific workload reaches its vault.

## Run against an existing evidence package

```bash
dotnet run --project tools/SecureNow.QuestionReplay -c Release -- \
  --azure-policy-baseline --zip captured-subscription.zip --out azure-policy-report.json
```

No cloud access or credentials are needed. The input is not modified and the output path must not already exist. Resource, assignment and scope ARM IDs are hashed by default. Use `--include-identifiers` to include raw IDs. Treat both output forms as tenant-confidential.

- **Actual configuration** comes from explicit resource properties. It does not follow from assignment presence, a configured effect, an exemption, a provider default, or a policy scan. Missing, malformed, conflicting, or stale configuration remains unknown. The freshness window is 24 hours and future evidence is not used.
- **Observed assignments** come from the existing normalized assignment inventory and richer policy documents. Exact resource Policy Insights observations support assignment inheritance when management-group ancestry is not a resource-ID prefix. An empty assignment list means no matching assignment was observed, not that none exists.
- When the package contains a matching assignment ID, that assignment's captured definition or initiative member controls attribution. A Policy Insights row for a different definition cannot create an audit, enforcement, or exemption claim for that assignment.
- **Policy effects and compliance** are reported per assignment and initiative member. `Deny` represents an applicable request-time guard in the captured evidence, not remediation or evidence that the resource passed. Audit, do-not-enforce, exclusions, and exemptions are separate. A positive enrollment requires matching scope and assignment/member evidence. `Enroll` without that evidence stays unknown even if a policy state exists. See [assignment structure](https://learn.microsoft.com/en-us/azure/governance/policy/concepts/assignment-structure), [enrollment](https://learn.microsoft.com/en-us/azure/governance/policy/concepts/enrollment-structure), [exemptions](https://learn.microsoft.com/en-us/azure/governance/policy/concepts/exemption-structure), and [compliance states](https://learn.microsoft.com/en-us/azure/governance/policy/concepts/compliance-states).
- **Dependency signals** are scoped to the exact resource and a fresh capture window. Shared Key, service SAS and account SAS are conflicts when disabling Shared Key. An explicitly identified [Microsoft Entra user delegation SAS](https://learn.microsoft.com/en-us/rest/api/storageservices/create-user-delegation-sas) is not a Shared Key dependency. [Generic SAS telemetry](https://learn.microsoft.com/en-us/azure/storage/common/shared-key-authorization-prevent#understand-how-disallowing-shared-key-affects-sas-tokens) does not distinguish signing methods. Public-network dependency and legacy TLS are similarly positive observations, and an unaffected observation is not a clean bill of health.

The assessor consumes `resources.json`, `policy-assignments.json`, `policy.json`, `policy-compliance.json`, and the existing redacted `dependency-observations.json` when present. Raw ARM `policyEnrollments` and `policyExemptions` arrays are optional within `policy.json`. The published collectors do not yet populate those arrays. The assessor matches assignment, enrollment, and exemption resource selectors against the inventory resource location and type. A resource must match all selectors within at least one group. Unsupported selectors, missing inventory fields, and unresolved ancestry are not proof of applicability. An explicit nonmatching assignment selector is reported as excluded. If a potentially applicable exemption cannot be resolved, effective policy stays unknown rather than reporting a confirmed deny. Azure-reported compliance remains visible separately.

The existing dependency rows must have a successful positive observation, exact target ARM ID, and valid time window. When supplied by a verified capture workflow, this increment understands the optional normalized keys `authenticationType`, `tlsVersion`, and `networkPath`. Examples are `ServiceSas`, `UserDelegationSas`, `TLS1_1`, and `PublicNetworkRequired`. It does not inspect credentials, SAS tokens, or raw traffic logs. Existing collectors do not guarantee these dimensions or complete workload coverage. Expanding collectors and adding a hosted/UI surface are outside this offline increment.
