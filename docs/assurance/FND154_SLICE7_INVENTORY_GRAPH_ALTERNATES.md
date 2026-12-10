> **Scope:** Contributor — inventory privilege-graph sibling alternates for bounded reachability.

# FND-154 slice 7 — inventory graph alternates

## Scope delivered

- `AttackerSecurityStateTraceInventoryGraphAlternateDiscoverer` adds read/write sibling data-plane edges on the same resource (privilege enumerator parity) as reachability-only alternates.
- `AttackerSecurityStateInventoryPrivilegeGraphLoader` builds `InventoryPrivilegePathGraph` from canonical snapshot detail when an inventory repository is available.
- Trace and FND-155 authority read surfaces pass the graph into `AttackerSecurityStateTraceAssembly` (shared alternate cap with slice 6).

## Still open

- Descendant control-to-data and credential-read sibling edges from `PrivilegePathEnumerator` (not only same-target read/write).
- Cross-request incremental checkpoint persistence (TB-2411 / analysis recovery).

## Verification

- `AttackerSecurityStateTraceInventoryGraphAlternateDiscovererTests`