> **Scope:** Engineering assessment of how safely ArchLucid and SecureNow can replace a component, plus the FND rows that record the follow-on work. Internal only. A backlog row does not authorize implementation, a second production host, a second DDL file, or a change to INV-006, ADR 0037, ADR 0104, TB-2400, or TB-2401.
>
> **Backlog:** [`../ACTIVE_TECHNICAL_BACKLOG.md`](../ACTIVE_TECHNICAL_BACKLOG.md) **FND-195**–**FND-199** (Medium, 2.0 foundations).
>
> **Peers:** [ADR 0001](adrs/0001-hosting-roles-api-worker-combined.md), [ADR 0037](adrs/0037-tenant-isolation-without-rls-defense-in-depth.md), [ADR 0104](adrs/0104-securenow-in-tenant-deployment.md), [INV-006](../library/ARCHITECTURE_INVARIANTS.md), [`composition-capability-registrars.md`](data/composition-capability-registrars.md), [`PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md), [`TECH_BACKLOG_TB2400_INDEX.md`](../library/TECH_BACKLOG_TB2400_INDEX.md).

# Modular deployment — replaceable units

**Created:** 2026-12-09  
**Status:** The [FND-195 registry](data/replaceable-units.json) and FND-198 adapter seams are delivered. The rows below distinguish verified guardrails from the remaining boot and cutover work. These are not 1.0 release blockers.

ArchLucid and SecureNow can roll API and Worker processes independently, pin an image digest, manage a Terraform leaf in its own state, and restore one tenant’s catalog. Those boundaries limit blast radius; they do not prove compatibility. Neither capability omission nor a physical product-catalog split is proven.

Production is two images. API, Worker, and Jobs share one image and select a process with `Hosting:Role` (ADR 0001). The operator UI is its own image. `AddArchLucidApplicationServices` always registers platform, authority, infra-evidence, and governance. TB-2400 proves that the three-facade host compiles; the FND-196 probe tests whether it can boot. One `ArchLucid.sql` and one DbUp journal per tenant catalog hold both product lines in production today. **TB-2401 phase 2** authorized 2026-12-10 ([ADR 0113](adrs/0113-tb2401-physical-catalog-split-authorized.md)); phase 3 cutover is not complete.

## Replaceable units today

Ease is how much of the swap is already configuration or an existing port. Safety is whether a wrong swap fails closed without taking the other product line or the other tenants with it.

| Unit | Ease | Safety | What works | What still binds it |
| --- | --- | --- | --- | --- |
| API vs Worker process | High | High | Same image. `Hosting:Role` selects the process. Scale and roll them apart. | One DI graph, one schema, one release. |
| Operator UI | High | High | Separate Next.js image. Product line is `NEXT_PUBLIC_ARCHLUCID_PRODUCT`. | Both shells call one API. |
| Terraform leaves | High | High | SQL, storage, Key Vault, network, Entra, and optional Redis or Cosmos each keep their own state. | The app still requires the SQL catalog and the full composition graph. |
| In-tenant SecureNow | Medium | Unproven | Same image. Terraform declares private infrastructure and customer-pinned digests. The API and Worker validate explicit `InTenant` configuration. | The root does not supply all runtime bindings. Billing, trial, and support telemetry isolation are not proven by a Terraform plan or a mode setting. |
| Tenant catalog | Medium | High | One Azure SQL database per tenant (ADR 0037). Replacing one catalog leaves the others alone. | Every capability’s tables move together. |
| Chat completion vendor | Medium | Medium | `ILlmProvider` and `ILlmProviderFactory`. A new chat vendor registers in `ArchLucid.Host.Composition`. | An embedding replacement must preserve vector model and dimension compatibility; fine-tuning submission is behind `IFineTuningJobSubmissionClient` (FND-198). |
| Secret store | Medium | Medium | Consumers use `ISecretProvider`. `SecretProviderKind` selects environment variables or Key Vault; composition resolves `ISecretProviderBackend` (FND-198). | Changing the production secret backend also affects the write adapter and startup policy (INV-005). |
| Artifact blob store | Medium | Medium | Text artifacts use `IArtifactBlobStore`; branding, cover logos, and support bundles use `ITenantRegionalArtifactBlobClients` / `ITenantRegionalArtifactBlobClient` application ports (FND-198). | Azure SDK types remain inside persistence adapters only. Chunking, deletion, and cleanup still use regional routing; an account swap must keep old references readable. |
| Product catalog engine | Low | Low | Sql and InMemory each have a full registrar, with parity tests. | InMemory is dev and demo. Production is `Microsoft.Data.SqlClient` and one `ArchLucid.sql`. |
| One capability | Low | Low | Four facades exist. The other product line’s routes return 403. A second host compiles against three facades. | Production always calls all four. The compile check does not boot without authority. Tables stay in one journal. |

## Strengths

**One wiring point.** INV-006 puts production registration in `ArchLucid.Host.Composition`. API and Worker share that graph. Architecture tests reject a stray `Add*` helper. A storage or vendor swap has one place to land.

**Paired persistence.** Sql and InMemory each have a full registrar. Parity tests fail when one side drops a repository. Demo and cloud-agent hosts use InMemory on that pair.

**Leaf infrastructure.** Foundation, platform, and app waves list leaves. Each leaf keeps its own state. Key Vault, storage, SQL, and private endpoints can be planned and replaced on their own state. ADR 0104 requires the in-tenant root to call modules. Hosted image `ignore_changes` stays on the hosted root. The in-tenant pin is the source of truth.

**Tenant blast radius.** ADR 0037 gives each tenant its own catalog. Scope guards stay in the in-tenant image, so a one-tenant install keeps the checks a second tenant would need.

**One release clock.** ADR 0104 keeps one image, one API contract, and one migration set for hosted and in-tenant. The route gate still returns 403 for the other product line inside that process. Explicit `SecureNow:Hosting` startup validation rejects an unknown mode or incomplete in-tenant SQL, Blob, and Key Vault configuration (INV-005).

## Weaknesses

**Facades are not yet deployment units.** `AddArchLucidApplicationServices` always registers all four capabilities. The strict FND-196 probe stops before serving health when Authority services are missing. Undeploying governance while keeping a working host is not a supported shape either.

**One catalog, one journal.** `ArchLucid.sql` is the contract between product lines. TB-2401 names integration events and logical keys for a future split and keeps `physicalCatalogSplitAuthorized` false. Replacing the authority tables today migrates SecureNow tables in the same script, on the same startup.

**A port is not a migration.** Azure SDK types are still legitimate inside the Azure adapters. Switching providers still requires registration, a release, and compatibility checks for data that already exists: embedding dimensions and identity, artifact references, and secrets and permissions. This work does not provide a runtime plugin loader or a cross-provider data migration.

**A role is a process.** `Hosting:Role` splits API, Worker, and Combined for blast radius and scale. The worker still starts hosted services from every capability.

**Configuration selects code that stays in the image.** Product line, edition, and hosting mode are configuration. Architecture code stays in a SecureNow process. ADR 0104 accepts that, with startup validation, so leak guards and the schema stay on one release.

## Constraints these rows preserve

- INV-006 remains the only production registration door. No plugin loader. **FND-003** manifest schema accepted via ADR 0109; runtime SDK remains future work.
- ADR 0104 stays in force: one image set until a later ADR. **FND-196** proves omission inside a compile-and-boot check. It does not add a production Container App.
- ADR 0037 stays in force: database-per-tenant, no SQL RLS, scope guards remain in the image.
- TB-2400 stays a compile check. **FND-196** is the missing boot proof.
- TB-2401 catalog contract stays authoritative. **FND-197** phase 2 authorization is recorded in ADR 0113; physical DDL cutover (phase 3) remains engineering work.
- **FND-001** (capability map) closed via [ADR 0107](adrs/0107-fnd-001-capability-ownership-bounded-contexts.md) (2026-12-10). FND-195–FND-199 name replaceable units only.

## Security, scalability, reliability, and cost

**Security.** Isolation, secrets, and ingress stay leaf resources plus startup checks. Two hosts on one journal would make a bad migration a cross-product event. **FND-197** waits for a separate journal per database before any catalog cut.

**Scalability.** Today’s knobs are replica count and per-tenant SQL. A second product host is a later deploy decision, after **FND-196** shows the omitted graph actually starts.

**Reliability.** A digest pin and a tenant restore are the safe swaps. A partial schema is not. Leaf state stays split so replacing Key Vault does not plan the SQL server.

**Cost.** The current shape is one pipeline and one always-on catalog per tenant. A second database, after an authorized catalog cut, adds a second always-on floor to every in-tenant install. That cost is part of the **FND-197** decision, not a surprise of the cut.

## FND plan

**FND-196**, **FND-198**, and **FND-199** can proceed in parallel after **FND-195**. **FND-197** stays last and stays gated on `physicalCatalogSplitAuthorized`.

| Order | ID | Outcome | Depends on |
| --- | --- | --- | --- |
| 1 | **FND-195** | Five named replaceable units, with the port or config key each one already has | — |
| 2a | **FND-196** | A host that skips `AddAuthorityCapability` starts and passes health | **FND-195** |
| 2b | **FND-198** | Embeddings, fine-tuning, the blob client, and secrets sit behind vendor-neutral ports | **FND-195** |
| 2c | **FND-199** | Each hosting mode declares the Terraform leaves it binds | **FND-195** |
| 3 | **FND-197** | One DDL file and one journal per surviving database, after the owner sets the TB-2401 flag | **FND-195**, TB-2401 flag |

### FND-195 — Replaceable-unit registry

**Delivered:** [`data/replaceable-units.json`](data/replaceable-units.json) inventories the existing seams, their limitations, and the excluded units. It is an engineering reference, not runtime configuration.

**Question:** Which five units is the platform allowed to replace, and which port or config key already names each one?

**Build:** A short registry, in this document’s spirit and in the machine-readable [`replaceable-unit-registry.v1.json`](data/replaceable-unit-registry.v1.json) beside [`product-capability-map.json`](data/product-capability-map.json), naming exactly:

1. Chat completion provider (`ILlmProvider` / `ILlmProviderFactory`).
2. Secret provider (`SecretProviderKind`).
3. Object store (`IArtifactBlobStore`, with the Azure client type called out).
4. Catalog engine (`ArchLucid:StorageProvider`, Sql and InMemory).
5. Product-line host (the four OP-05 facades, still all registered in production).

**Reuse:** OP-05 registrar notes, the product-capability map, and INV-006. Registration stays in `ArchLucid.Host.Composition`.

**Done when:** The registry lists those five units, the existing type or config key for each, and the units that are explicitly out of scope (a plugin loader, a second image, a second production Container App). Production DI, Terraform, and SQL are unchanged.

**Out of scope:** Implementing a new adapter. **FND-003** runtime plugin SDK. **FND-001** closed via ADR 0107.

### FND-196 — Capability omission boot proof

**Progress:** Platform now owns the shared actor context, graph projection cache, and trace persistence; Infra Evidence owns its diagram parsers and simulator interpreter. The opt-in diagnostic reuses the TB-2400 three-facade registration list and validates scopes and registrations before attempting loopback health. Run it with `dotnet run --project build/compile-checks/secure-now/BootProbe/SecureNow.BootProbe.csproj -c Release`. The latest run rejected 77 registrations and did not start. Root classes include shared run detail and findings reads, Authority replay and execution still registered by Platform storage, and evidence or governance services that rely on the current completion pipeline. The next split must keep canonical sealed-manifest reads and governance audit intact while moving execution-only registrations behind Authority.

**Question:** Can a host that does not call `AddAuthorityCapability` start and serve health?

**Build:** A boot check, beside the TB-2400 compile check, that constructs the host from platform, infra-evidence, and governance only, starts it, and reads a health response. Unresolved dependencies fail the check.

**Reuse:** `AddPlatformCapability`, `AddInfraEvidenceCapability`, `AddGovernanceCapability`, and `scripts/ci/check_tb2400_secure_now_compile_boundary.sh`. The compile check stays. This row adds the runtime proof the compile check explicitly withholds.

**Done when:** The check passes with authority unregistered, and a negative control fails when the host still references `ArchLucid.Application.Runs`. No production Container App, Terraform worker, or second migrator is added.

**Out of scope:** Splitting SQL (**FND-197**). Changing INV-006. Deploying SecureNow on its own API.

### FND-197 — Catalog cut after owner authorization

**Gate unchanged:** Do not create another DDL file, journal, or migrator while `physicalCatalogSplitAuthorized` is false. A future mapping must account for the existing `FK_AzureExtractorPackages_Runs` and `FK_CloudInventoryExtractorPackages_Runs` constraints: if those packages and `dbo.Runs` land in different catalogs, the references need an owner and a logical correlation path before either side can be cut. These are examples from the current DDL, not an exhaustive dependency inventory.

**Question:** After the owner allows a physical catalog split, how does each surviving database get its own DDL file and journal?

**Build:** Follow [`PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md). Phase 2 is the owner setting `physicalCatalogSplitAuthorized` to true. Phase 3 adds `ArchLucid.SecureNow.sql` (or the name the contract then requires), moves the named table bands, and gives each database its own DbUp journal. Cross-product references stay integration events and logical keys (`TenantId`, `RunId`, `ManifestHash`, `SnapshotId`).

**Reuse:** The TB-2401 contract, `ProductLineCatalogSplitContractTests`, and `scripts/ci/check_tb2401_product_line_catalog_contract.sh`. ADR 0037 still isolates tenants. This row isolates product-line catalogs from each other.

**Done when:** The flag is true by an owner change, each surviving database has one DDL file and one journal, and the contract tests reject a cross-database foreign key and a second journal against the same catalog.

**Out of scope:** Setting the flag inside an implementation session that the owner did not authorize. Dual-write foreign keys. SQL RLS. A second migrator against the current catalog while the flag is false.

### FND-198 — Vendor-neutral ports for the remaining Azure-typed adapters

**Implementation:** Reuse `IEmbeddingService` and `ISecretProvider`, keeping current Azure bindings, cache and retry behavior, and production Key Vault policy. Pass typed training records through `IFineTuningJobOrchestrator` without choosing an Azure JSONL wire format in application orchestration. Branding, cover logos, and support bundles now call `ITenantArtifactBytesStore`; their Azure adapter keeps regional selection and tenant-prefixed object paths. Azure fine-tuning submission remains fail-closed.

**Question:** Can embeddings, fine-tuning, artifact bytes, and secrets be replaced the way chat completion already can?

**Build:** Vendor-neutral ports, registered only from `ArchLucid.Host.Composition`, for:

- Embeddings, beside `IOpenAiEmbeddingClient` / `AzureOpenAiEmbeddingClient`.
- Fine-tuning, beside `AzureOpenAiFineTuningJobOrchestrator`.
- Artifact bytes, so callers of `IArtifactBlobStore` do not depend on `BlobServiceClient`.
- Secrets, so a third `SecretProviderKind` can be added without editing call sites that currently know Key Vault by name.

Azure OpenAI and Azure Blob remain the production adapters.

**Reuse:** `ILlmProvider` is the pattern. INV-010 still owns outbound HTTP. INV-005 still fail-closes a production secret misconfiguration.

**Done when:** Each of the four seams has a port, the current Azure adapter is the registered implementation, and a test registers a fake adapter without referencing the Azure SDK type. No AWS or Google Cloud Terraform estate is added.

**Out of scope:** A second cloud’s landing zone. Changing buyer-facing hosting claims. **FND-003** plugin discovery.

### FND-199 — Hosting mode binds its Terraform leaves

**Progress:** Both Terraform profiles declare required and optional leaves. The hosted wrapper uses a provider-free plan to reject a missing required root before starting the deployment wave. The in-tenant output preconditions and mock-provider plan fixtures exercise missing infrastructure and invalid digest pins. The API and Worker reject missing SQL topology, Blob, and Key Vault configuration in `InTenant` mode. The in-tenant root does not supply all those settings today; SQL system-catalog provisioning and workload bindings, data-plane permissions, and live startup remain unverified. Hosted defaults and existing production startup checks stay unchanged.

**Question:** Which leaves must exist for each hosting mode, and what fails when one is missing?

**Build:** A declaration, per hosting mode (`ArchLucidHosted`, `InTenant`), of the Terraform leaves that mode binds. `apply` for that mode fails the plan when a required leaf is absent. Host startup fails when the process needs a leaf the mode did not provision. Optional leaves (Redis, Cosmos, Logic Apps) stay optional and stay named as optional.

**Reuse:** `infra/apply-saas.ps1 -MultiRoot`, the foundation / platform / app composition roots, and the ADR 0104 module-reuse rule. Leaf state addresses stay as they are.

**Done when:** The declaration lists required and optional leaves for both hosting modes, a fixture plan fails when a required leaf is dropped, and a host fixture fails closed when a required binding is missing. Hosted `lifecycle.ignore_changes` on the image is absent from the in-tenant declaration.

**Out of scope:** Collapsing leaves into one Terraform state. Applying Azure from this row. Copying `terraform-container-apps/` into the in-tenant root.
