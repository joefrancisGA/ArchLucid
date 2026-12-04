> **Scope:** Contributor-reference — option-preserving API split follow-on **TB-2400**–**TB-2401** (former Composer holds **OP-07** / **OP-08**). Merge into `TECH_BACKLOG.md` summary table + detail sections when that file is stable. Not a buyer or operator document.

# Option-preserving API split — second host + catalog split (TB-2400–TB-2401)

**Opened:** 2026-09-10. Owner ask: promote Composer holds **OP-07** (second HTTP host) and **OP-08** (catalog / DDL split) to technical backlog items after **OP-01**–**OP-06** shipped on branch `cursor/option-preserving-api-prompts-3024`.

**Thesis:** Architecture and SecureNow remain **one API + one Worker + one SQL catalog** until these rows are explicitly picked up. **OP-01**–**OP-06** delivered the modularization graph (capability map, namespace ratchet, product-line signal, route 403 gate, four composition facades, worker hosted-service map). **TB-2400** is a **compile-check** second web project — not a clone of `AddArchLucidApplicationServices`. **TB-2401** is the **last** cut: named integration contract + one DDL file **per surviving database** — not gradual dual-write on day one.

**Prerequisites (Done — do not re-run as OP sessions):** **OP-01** `product-capability-map.json`; **OP-02** namespace allowlist + ratchet; **OP-03** `ProductLine:Deployment` + optional `X-ArchLucid-Product-Line`; **OP-04** route gate; **OP-05** `AddPlatformCapability` / `AddAuthorityCapability` / `AddInfraEvidenceCapability` / `AddGovernanceCapability`; **OP-06** `product-capability-worker-map.json`. Canonical prompts: [`OPTION_PRESERVING_API_SPLIT_COMPOSER_PROMPTS.md`](../architecture/OPTION_PRESERVING_API_SPLIT_COMPOSER_PROMPTS.md).

**Do not implement without owner pickup of the matching TB row:** Do **not** add `SecureNow.Api`, `ArchLucid.Host.Security`, a second Worker, `ArchLucid.SecureNow.sql`, split DbUp journals, or long-lived `architecture` vs `security` git branches from agent sessions. **PL-05** (one API, two UI shells) stays in force until **TB-2400** ships. **ADR 0037** tenant-catalog model stays until **TB-2401** ships with an explicit anti-corruption / events story.

**Ship order:** **TB-2400** only after owner directs that row (compile fail on `AddAuthorityCapability` / `Application.Runs`). **TB-2401** only after **TB-2400** decision record **or** a separate owner reopen that quotes integration-contract scope — never implied by **TB-2400** alone.

| ID | Title | Quality | Pri | Window | Size |
| --- | --- | --- | --- | --- | --- |
| TB-2400 | Second HTTP host compile check (`SecureNow.Api` facade-only references) — **Done** 2026-12-04 | Architectural integrity | P2 | V1.1 | L |
| TB-2401 | Product-line catalog / DDL split (integration contract **Done** 2026-12-04; physical DDL gated) | Architectural integrity | P2 | V2 | XL |

---

## TB-2400 — Second HTTP host compile check (OP-07) (P2) — **Done** (2026-12-04)

**Window:** V1.1 — post-modularization extract option. **Not** V1 GA scope.

**Priority:** P2.

**Source:** Composer **OP-07** promoted to backlog 2026-09-10. Paste prompt: [`.cursor/prompts/option-preserving-api-07-second-host-hold.md`](../../.cursor/prompts/option-preserving-api-07-second-host-hold.md).

**Problem:** A second Kestrel host that still calls monolithic `AddArchLucidApplicationServices` is a deploy clone, not an extract. Without a compile-time proof that a SecureNow-facing host can reference only platform + infra-evidence + governance facades, teams will fork `Program.cs` early and double auth/health/OpenAPI while SQL + Worker remain shared.

**Approach:**

1. Confirm **OP-01**–**OP-06** artifacts green (map, ratchet, signal, 403 gate, four facades, worker map).
2. Add a **named branch** web project (e.g. compile-check only; may ship as solution filter, not production deploy).
3. Project references **only** `AddPlatformCapability`, `AddInfraEvidenceCapability`, `AddGovernanceCapability` — **must fail to compile** if it references `AddAuthorityCapability`, `Application.Runs`, or authority-only modules.
4. **One** DbUp migrator process; **one** `ArchLucid.sql` journal (**TB-2401** not reopened).
5. **One** `ArchLucid.Worker` unless a separate Worker split is explicitly filed.

**Acceptance:** Compile-check project builds with facade subset; intentional `AddAuthorityCapability` reference fails CI; no second production Container App / Terraform worker split in the same PR; dual-start docs still describe one API until owner promotes deploy.

**Out of scope:** Production SecureNow API cutover; splitting SQL (**TB-2401**); INV-006 changes; second Next.js app; GTM **M-90** / **M-44** / **M-91** / **M-92**; **TB-135** / **TB-136** assurance programs.

**Peers:** `docs/architecture/data/composition-capability-registrars.md`, `docs/architecture/data/product-capability-map.json`, `docs/architecture/data/product-capability-worker-map.json`, ADR 0001 hosting roles, **PL-05**.

**Size estimate:** L.


### Compile check

On a checkout containing the proof, run `bash scripts/ci/check_tb2400_secure_now_compile_boundary.sh`. The path-scoped PR workflow runs the same command with the repository's pinned SDK. The command first builds the facade-only library in Release, then compiles two otherwise identical variants. It requires the compiler to reject an `AddAuthorityCapability` call (CS1061) and a `global::ArchLucid.Application.Runs` type reference (CS0400, because no global `ArchLucid` namespace is visible), independently and at the expected source files.

`build/compile-checks/secure-now/Api/SecureNow.Api.csproj` uses the web SDK but has no executable entry point, publishing, packaging, or normal solution membership. It references only the compile facade. The facade delegates the Platform, Infrastructure Evidence, and Governance signatures to the **existing** API-role registrars in Host.Composition. The compile proof does not imply that the underlying registrar implementation assemblies have been physically split, that their services can resolve without Authority at runtime, or that an independent host can run.

Both local UI shells still use one API. Production continues to use the existing API, Worker, SQL catalog, and DbUp migrator. This proof changes no production DI, startup scripts, Terraform, or database topology. **TB-2401 remains separate.**

---

## TB-2401 — Product-line catalog / DDL split (OP-08) (P2) — **Done** (2026-12-04)

**Window:** V2 — **last** in the option-preserving sequence.

**Priority:** P2.

**Closure (2026-12-04 — integration-contract phase):** Published [`PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](../architecture/PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md) + `data/product-line-catalog-split-contract.json` (table bands, zero dual-write-FK migration phases, prohibited DDL paths). CI + `ProductLineCatalogSplitContractTests` enforce `physicalCatalogSplitAuthorized: false` until owner reopens phase 2.

**Acceptance (met):** Named integration contract; migration plan with no dual-write FK phases; no second DDL file while unauthorized; ADR 0037 unchanged.

**Physical cut (deferred):** `ArchLucid.SecureNow.sql`, `Migrations/SecureNow/`, and separate journals — only after `physicalCatalogSplitAuthorized: true`.

**Peers:** `docs/library/SQL_SCRIPTS.md`, `ArchLucid.Persistence/Scripts/ArchLucid.sql`, ADR 0037, **TB-2400**.

**Size estimate:** XL (contract phase **S** shipped; remainder XL).
