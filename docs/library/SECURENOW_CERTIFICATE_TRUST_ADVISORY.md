> **Scope:** Contributor-reference — offline evidence checks for certificate trust inventory, advisory correlation, and safe replacement planning (FND-014/015).

# SecureNow certificate trust dependency and advisory correlation

[Issue #8237](https://github.com/joefrancisGA/ArchLucid/issues/8237) adds a read-only reference module for correlating certificate chains and effective trust anchors across VMs, containers, gateways, and runtimes with scoped advisory leads. SAML 2.0 metadata signing thumbprint discovery follows the same thumbprint contract as `ArchLucid.Core.Auth.Saml.SamlIdpMetadataFileDiagnostics`; production SAML validation remains on the .NET host.

- **Inventory and posture** use caller-supplied leaf identifiers, issuer links, and optional effective anchor overrides. TLS and signing usages are modeled separately. Disconnected hosts and missing or stale runtime evidence remain **unknown** — advisory text alone never marks a host distrusted.
- **Advisory correlation** intersects independently verified advisory certificate or anchor identifiers with scoped runtime inventory. Unverified leads (for example eMudhra-motivated reports) may surface matches but **compromise_correlated** stays false until `independently_verified` is true and anchors align with observed certificates.
- **Replacement planning** reuses FND-014 simulation and FND-015 rollback planning. Scoped inverse steps use per-host `tls-trust-anchor` or `signing-trust-anchor` keys. Planning fails closed on tenant or project mismatch, compromised target anchors, or rollback steps that would restore compromised roots.

This module does not scan live hosts, import private keys, write trust stores, or assert compromise without verified advisory plus runtime intersection.

## Offline .NET runtime evidence gate

Use the application-layer `RuntimeCertificateEvidenceVerifier` for an offline assessed observation, not the raw Core path assessor when provenance matters. The caller supplies a host-authorized tenant/workspace/project scope, the exact runtime and TLS server or code-signing purpose, and the expected DER SHA-256 leaf fingerprint. The server-owned collector key source must independently authorize the key registration for that complete scope. There is no default key source and no live or customer-facing wiring.

The gate verifies a P-256/SHA-256 signature over the exact versioned payload, including the scope, collector key ID, leaf, anchors/distrust, revocation policy and capture time. It accepts only captures at most 15 minutes old, with capture no later than issuance, issuance no later than evaluation, and an unexpired attestation of at most 15 minutes' lifetime. Missing, stale, unauthorized or mismatched evidence yields **Unknown** with no chain or evidence reference. Verified evidence is referenced by its payload SHA-256. Leaf date validity and path trust remain independent, and a signature does not supply missing revocation evidence.

Results describe the observed path **at capture time**. This gate does not collect evidence, implement a production key registry, select the latest observation, enforce a durable replay watermark, or change SAML authentication. A replay within the freshness window is still only a point-in-time observation.

## Focused checks

From repository root (requires `cryptography` and `jsonschema` like other FND reference tests):

```sh
python -m unittest discover -s scripts/tests -p 'test_azure_certificate_trust_advisory.py' -v
```