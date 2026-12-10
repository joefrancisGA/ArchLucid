> **Scope:** Contributor — cross-request bounded reachability incremental reuse.

# FND-154 slice 9 — cross-request execution cache

## Scope delivered

- `IAttackerSecurityStateBoundedReachabilityExecutionCache` with tenant-scoped keys `(project scope, pathId, executionDigest)`.
- Process-wide `AttackerSecurityStateBoundedReachabilityExecutionMemoryCache` (singleton) stores cloned responses for reuse across HTTP requests on the same host.
- `AttackerSecurityStateBoundedReachabilityIncrementalContext` hydrates from the cache when the in-request slot misses; `Search` accepts `ProjectScopeKey` for cache lookup and publish.
- Authority and trace query surfaces pass project scope into bounded reachability search.

## Still open

- Recovery checkpoint read-through: [slice 10](FND154_SLICE10_RECOVERY_CHECKPOINT_READTHROUGH.md); lease-gated checkpoint writes remain open.
- Distributed cache coherence across API instances.

## Verification

- `AttackerSecurityStateBoundedReachabilityExecutionMemoryCacheTests`