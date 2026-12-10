> **Scope:** Contributor — automatic alternate transitions from persisted snapshot path search.

# FND-154 slice 6 — snapshot alternate discovery

## Scope delivered

- `AttackerSecurityStateTraceAlternateTransitionDiscoverer` projects diverging hops from sibling paths in the same snapshot (shared witness prefix, first differing transition → reachability-only alternate).
- `AttackerSecurityStateTraceAssembly` and trace/authority read surfaces load `ListWithHopsBySnapshotAsync` and pass the snapshot search graph (caps: 16 alternates, 64 sibling paths evaluated).
- Feasibility remains witness-only; alternates affect bounded reachability / FND-155 authority when branching applies.

## Still open

- Same-target read/write inventory-graph alternates delivered in [slice 7](FND154_SLICE7_INVENTORY_GRAPH_ALTERNATES.md).
- Cross-snapshot / cross-engine graph union.

## Verification

- `AttackerSecurityStateTraceAlternateTransitionDiscovererTests`