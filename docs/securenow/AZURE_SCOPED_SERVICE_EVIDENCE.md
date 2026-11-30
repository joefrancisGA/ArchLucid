# Scoped Azure service and identity evidence

The [offline reference](../../scripts/integration/azure_scoped_service_evidence.py)
accepts normalized records that an authorized reader has already resolved to one
tenant and project. It adds no collector, endpoint, probing, or cloud mutation.
The product dashboards and archive readers do not yet call this reference.

- **Exposure, [#8238](https://github.com/joefrancisGA/ArchLucid/issues/8238).**
  For Cassandra, report the captured subnet attachment and separately identify
  missing configured Cassandra diagnostic categories. For Foundry and Machine
  Learning workspaces, keep recorded public access, private-endpoint attachment,
  and DNS evidence for the specific client subnet distinct. Carry recorded
  identities and data-store references without inferring reachability or CVE
  exposure. Missing, foreign, conflicting, or unbound DNS records cannot support
  a DNS conclusion. A DNS match is not a live connectivity check.
- **Telemetry, [#8239](https://github.com/joefrancisGA/ArchLucid/issues/8239).**
  Pair a management-plane operation with a managed-identity token event only for
  the same project, principal, exact ARM target, and time window. Collapse
  identical deliveries, reject conflicting IDs, and keep unresolved targets and
  feed retention gaps explicit. A pair is a time correlation, not proof that a
  token performed the operation or that compromise occurred. Grouped identity
  records need expansion and trusted target resolution upstream. Resource
  diagnostic ingestion and live tenant validation remain out of scope.

Microsoft references for [managed identity sign-ins](https://learn.microsoft.com/en-us/entra/identity/monitoring-health/concept-managed-identity-sign-ins)
and [Azure ML private networking and DNS](https://learn.microsoft.com/en-us/azure/machine-learning/concept-secure-online-endpoint?view=azureml-api-2).

Run the deterministic checks from repository root.

```sh
python3 -m unittest scripts.tests.test_azure_scoped_service_evidence -v
```
