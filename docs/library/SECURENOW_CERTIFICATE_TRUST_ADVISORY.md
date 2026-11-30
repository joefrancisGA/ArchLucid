> **Scope:** Contributor-reference — offline evidence checks for certificate trust inventory, advisory correlation, and safe replacement planning (FND-014/015).

# SecureNow certificate trust dependency and advisory correlation

[Issue #8237](https://github.com/joefrancisGA/ArchLucid/issues/8237) adds a read-only reference module for correlating certificate chains and effective trust anchors across VMs, containers, gateways, and runtimes with scoped advisory leads. SAML 2.0 metadata signing thumbprint discovery follows the same thumbprint contract as `ArchLucid.Core.Auth.Saml.SamlIdpMetadataFileDiagnostics`; production SAML validation remains on the .NET host.

- **Inventory and posture** use caller-supplied leaf identifiers, issuer links, and optional effective anchor overrides. TLS and signing usages are modeled separately. Disconnected hosts and missing or stale runtime evidence remain **unknown** — advisory text alone never marks a host distrusted.
- **Advisory correlation** intersects independently verified advisory certificate or anchor identifiers with scoped runtime inventory. Unverified leads (for example eMudhra-motivated reports) may surface matches but **compromise_correlated** stays false until `independently_verified` is true and anchors align with observed certificates.
- **Replacement planning** reuses FND-014 simulation and FND-015 rollback planning. Scoped inverse steps use per-host `tls-trust-anchor` or `signing-trust-anchor` keys. Planning fails closed on tenant or project mismatch, compromised target anchors, or rollback steps that would restore compromised roots.

This module does not scan live hosts, import private keys, write trust stores, or assert compromise without verified advisory plus runtime intersection.

## Focused checks

From repository root (requires `cryptography` and `jsonschema` like other FND reference tests):

```sh
python -m unittest discover -s scripts/tests -p 'test_azure_certificate_trust_advisory.py' -v
```