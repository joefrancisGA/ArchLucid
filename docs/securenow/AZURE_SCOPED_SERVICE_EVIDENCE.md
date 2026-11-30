# Scoped Azure control-plane and managed identity telemetry

The [offline reference](../../scripts/integration/azure_scoped_service_evidence.py)
accepts normalized observations an authorized reader has resolved to one tenant,
workspace, and project. It adds no collector, endpoint, probing, or cloud
mutation. Existing service exposure assessment is documented separately in the
[SecureNow exposure reference](../library/SECURENOW_SERVICE_EXPOSURE_EVIDENCE.md).

For [#8239](https://github.com/joefrancisGA/ArchLucid/issues/8239), pair a
management-plane operation with a managed-identity token event only for the
same scope, principal, exact ARM target, and time window. Collapse identical
deliveries, reject conflicting IDs, and keep unresolved targets and coverage
gaps explicit. Diagnostic windows are tracked independently. Diagnostic rows
do not stand in for management activity or token events. A pair is a time
correlation, not proof that a token performed the operation or that compromise
occurred.

[Managed identity sign-in records](https://learn.microsoft.com/en-us/entra/identity/monitoring-health/concept-managed-identity-sign-ins)
may be grouped. Expansion, authoritative target binding and feed scoping
must happen upstream. Directory-only targets, resource diagnostic ingestion,
and product wiring are outside this reference slice.

Run the deterministic checks from repository root.

```sh
python3 -m unittest scripts.tests.test_azure_scoped_service_evidence -v
```
