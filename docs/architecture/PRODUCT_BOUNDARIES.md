> **Scope:** Current product ownership and dependency direction within the shared deployment.

# ArchLucid and SecureNow product boundaries

The current deployment has one API, one Worker, and one SQL catalog. These are
shared hosts, not proof that each product can be deployed independently. The
capability map in `data/product-capability-map.json` assigns API controllers
and Application namespace clusters to platform, authority, infra-evidence,
or governance. The Worker map assigns hosted services. Both maps are checked
by `ArchLucid.Architecture.Tests`.

| Capability | Owner | Contract boundary |
| --- | --- | --- |
| Platform | Shared identity, tenancy, operations, and delivery | Core/Contracts ports and host composition |
| Authority | ArchLucid architecture runs, agents, synthesis, and review | Core/Contracts ports; no SecureNow operational engine dependency |
| Infra-evidence | Inventory and SecureNow operational security analysis | Snapshot and security contracts in Core/Contracts |
| Governance | Shared policy and approval workflows | Core/Contracts ports; product-specific consumers compose at the host |

The existing namespace ratchet prevents new platform, infra-evidence, and
governance dependencies on authority internals without a shrinking allowlist.
`SecureNowProductBoundaryTests` protects the reverse direction: authority and
platform Application types cannot depend on SecureNow architect, operational
finding, exception, asset-assertion, and remediation implementation namespaces.
If a type must cross that boundary, introduce a product-neutral port or DTO in
Core/Contracts, or coordinate it at the host. Keep a product-specific DTO in
its owning capability when sharing it would misrepresent its semantics.

This is an incremental dependency guard, not a second host or database split.
`TECH_BACKLOG_TB2400_INDEX.md` tracks those larger extraction decisions.

## FND-001 logical contexts (2.0 planning)

[FND-001](FND-001_CAPABILITY_BOUNDARIES.md) names five **logical** ownership contexts for long-horizon design (architecture intelligence, SecureNow defense, shared evidence, governance, future remediation/verification). They are **not** a fifth registry beside this file.

Accepted crosswalk: [ADR 0107](adrs/0107-fnd-001-capability-ownership-bounded-contexts.md). Summary:

| FND-001 context | Maps to capability |
| --- | --- |
| ArchLucid architecture intelligence | `authority` |
| SecureNow defense | `infra-evidence` |
| Shared evidence | Cross-cutting rules across capabilities |
| Governance | `governance` |
| Remediation/verification (future) | `infra-evidence` surfaces today; governance for approvals; no autonomous executor authorized |

New controllers and Application namespaces must still land on exactly one OP-01 capability in `product-capability-map.json`. FND-001 contexts guide **what** a change may decide, not **where** to register it without map updates.
