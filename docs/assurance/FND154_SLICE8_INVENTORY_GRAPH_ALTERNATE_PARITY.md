> **Scope:** Contributor — extended inventory-graph alternates aligned with privilege enumerator edge parity.

# FND-154 slice 8 — inventory graph alternate parity

## Scope delivered

- `InventoryPrivilegePathGraphAlternateEdgeParity` centralizes witness-hop eligibility and alternate-edge matching.
- Same-target alternates: read/write (slice 7), control-to-data read/write pairs, credential-read siblings (`CanAddCredential` ↔ `CanRead`).
- Descendant control-to-data: distinct child resources under a prior `HasRole` scope hop when inference matches enumerator control-to-data sources.

## Still open

- Cross-request execution cache: [slice 9](FND154_SLICE9_CROSS_REQUEST_EXECUTION_CACHE.md); durable analysis-recovery lease checkpoints remain open.
- App-settings credential-read reverse pairing beyond single-hop `CanRead` witnesses.

## Verification

- `AttackerSecurityStateTraceInventoryGraphAlternateDiscovererTests`