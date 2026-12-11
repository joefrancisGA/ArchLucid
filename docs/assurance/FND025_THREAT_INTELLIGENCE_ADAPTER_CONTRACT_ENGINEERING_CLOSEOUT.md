> **Scope:** FND-025 threat intelligence adapter contracts at exchange-schema scope only.

# FND-025 threat intelligence adapter contract engineering closeout

**Closed:** 2026-12-11  
**Scope:** Feed adapter license/provenance/staleness metadata and indicator validation exchange schema.

## Delivered

- [ADR 0130](../architecture/adrs/0130-fnd-025-threat-intelligence-adapter-contract.md) (**Accepted**).
- `schemas/architecture/threat-intelligence-adapter-contract/1.0.0.schema.json` and catalog record `architecture.threat-intelligence-adapter-contract`.
- `scripts/integration/fnd025_threat_intelligence_adapter_contract.py` and `scripts/tests/test_fnd025_threat_intelligence_adapter_contract.py`.
- `.github/workflows/fnd025-threat-intelligence-adapter-contract.yml` (`workflow_dispatch`).

## Not claimed

- Live STIX/TAXII connectors, licensed feed redistribution, or production IOC enforcement APIs.
- Owner legal sign-off on commercial or government threat feeds.

## Follow-up

Defensive hypothesis and falsification engine (FND-026) is the next Low foundations table row after FND-025.