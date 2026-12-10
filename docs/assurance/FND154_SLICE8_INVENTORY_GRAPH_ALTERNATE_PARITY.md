> **Scope:** Contributor — extended inventory-graph alternates aligned with privilege enumerator edge parity.

# FND-154 slice 8 — inventory graph alternate parity

## Scope delivered

- `InventoryPrivilegePathGraphAlternateEdgeParity` centralizes witness-hop eligibility and alternate-edge matching.
- Same-target alternates: read/write (slice 7), control-to-data read/write pairs, credential-read siblings (`CanAddCredential` ↔ `CanRead`).
- Descendant control-to-data: distinct child resources under a prior `HasRole` scope hop when inference matches enumerator control-to-data sources.

## Still open

- Cross-request incremental checkpoint persistence (TB-2411 / analysis recovery).
- App-settings credential-read reverse pairing beyond single-hop `CanRead` witnesses.

## Verification

- `AttackerSecurityStateTraceInventoryGraphAlternateDiscovererTests`