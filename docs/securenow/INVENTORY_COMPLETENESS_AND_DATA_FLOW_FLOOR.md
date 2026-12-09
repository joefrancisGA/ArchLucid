> **Scope:** Owner decisions (2026-12-07) for Azure inventory completeness and the Data flow diagram floor. Engineering rows are **FND-185**–**FND-191** and **FND-194** (inventory GET budget) in [`ACTIVE_TECHNICAL_BACKLOG.md`](../ACTIVE_TECHNICAL_BACKLOG.md). **AI exposure FND-192** (Foundry visibility) is a separate track. A backlog row does not authorize implementation.
> **Spine:** [`../library/INFRA_EVIDENCE_PLANE.md`](../library/INFRA_EVIDENCE_PLANE.md) · [`TECHNICAL_BACKLOG.md`](TECHNICAL_BACKLOG.md)

# Inventory completeness and Data flow floor

## Why these rows exist

Normalized inventory keeps a **curated flatten** (`HostedAzureInventoryResourcePropertyExpander`). Subscription list payloads are often thin. Data-flow staging **omits** whole providers that are not pipeline stages. Those choices dropped ARM fields and hid data participants. The owner asked for comprehensive collection and a Data flow diagram that cannot drop sources, movement, or network access to data.

These rows are **Medium**. They are not release blockers and must not jump the Critical FND-130+ queue.

## Locked decisions

| Topic | Decision |
| --- | --- |
| Forensic package | Whole ARM resource JSON per inventoried resource |
| Secrets | Never store secret values. Replace classified paths with the placeholder `[REDACTED_NOT_IN_PACKAGE]` so JSON shape remains |
| Snapshot | Auto-flatten non-secret property paths. Keep indexed association keys until the manifest proves parity |
| Manifest | Strict promised flattened keys for supported ARM types. CI fails when a fixture is missing a promised key |
| Data flow floor | Show every evidenced **data source**, **data movement** edge, and **network access path to a data store** |
| Data flow ceiling | Do **not** require every inventory type on Data flow |
| Architecture diagram | Keep the comprehensive inventory forest. Do not move that job onto Data flow |

## Slice order

1. **FND-185** — this record (no collector change). **Engineering closed** for the decision record ([closeout](../assurance/FND185_INVENTORY_FLOOR_ENGINEERING_CLOSEOUT.md); owner-approved lock).
2. **FND-186** — secret-path catalog and placeholder. **Engineering closed** for `resources.json` property bags ([#10237](https://github.com/joefrancisGA/ArchLucid/pull/10237); [closeout](../assurance/FND186_INVENTORY_SECRET_ENGINEERING_CLOSEOUT.md)).
3. **FND-187** — forensic whole-resource JSON; type-scoped Reader GET when list properties are empty or truncated. **Engineering closed** ([#10279](https://github.com/joefrancisGA/ArchLucid/pull/10279); [closeout](../assurance/FND187_INVENTORY_FORENSIC_ARM_ENGINEERING_CLOSEOUT.md)).
4. **FND-188** — auto-flatten into snapshot keys, with a row-size cap that points at the forensic document. **Engineering closed** ([#10294](https://github.com/joefrancisGA/ArchLucid/pull/10294); [closeout](../assurance/FND188_INVENTORY_AUTO_FLATTEN_ENGINEERING_CLOSEOUT.md)).
5. **FND-189** — strict manifest and fixture CI, phased by ARM family. **Engineering closed** ([closeout](../assurance/FND189_INVENTORY_MANIFEST_ENGINEERING_CLOSEOUT.md)).
6. **FND-190** — Data flow floor oracle (sources, movement, hops to stores). Missing evidence is a gap caption, not a silent omit. **In progress:** core `AzureInventoryDataFlowFloorOracle`, compile/Mermaid honesty captions, parameterized assurance cases under `tests/assurance/inventory-floor/fnd190-data-flow-floor-oracle-*-case.json`, manual package-slice and hosted golden ZIP integration (`fnd190-hosted-golden-zip-expected.json`); engineering closeout still open.
7. **FND-191** — collector companions the floor needs (firewall subnet, private-endpoint target, app VNet integration, ADF and Logic App links). **Engineering closed** ([closeout](../assurance/FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_CLOSEOUT.md)). Reuse DFV-26/27 and IE-RF. Do not greenfield SN-DF or SN-PE.
8. **FND-194** — Reader-only GET budget and package-size warnings. **Engineering closed** ([closeout](../assurance/FND194_INVENTORY_GUARDRAILS_ENGINEERING_CLOSEOUT.md)). Stopped collection is a completeness warning. (Renumbered from inventory **FND-192** on 2026-12-08.)

## Constraints

- One Azure collector family. No second ZIP product, no ARM writes, no `terraform apply`.
- `runtime.*` stays reserved. Only the existing App Service allowlist is imported runtime configuration.
- Comprehensive collection still has a **cost and size bound** (**FND-194**). Overflow goes to the existing artifact blob store with a package pointer.
- Re-fetch of secret values from Azure stays a separate authorized read. The package never holds the secret.

## Non-goals

- Showing every ARM type on the Data flow canvas.
- Replacing or simplifying the comprehensive architecture / inventory diagram.
- Treating control-plane composition as observed packet flow.
