# FND-070 executable inventory falsification

ArchLucid's adversarial review and SecureNow's evidence-path explanations reuse the
existing read-only checks of authorized Azure inventory. They record challenges as
advisory evidence, independently of finding publication, path verdicts, and provider
qualification. They do not issue Azure requests or introduce model calls.

| Exact configuration claim | Refuted by the scoped observation | Survived within the tested scope |
| --- | --- | --- |
| Azure resource public network access is disabled | Explicitly enabled | Explicitly disabled |
| Azure Storage configured minimum TLS is exactly 1.2 | A recognized different value, including 1.3 | Exactly 1.2 |
| Azure Storage Shared Key access is explicitly disabled | `allowSharedKeyAccess=true` | `allowSharedKeyAccess=false` |

A supported resource binding with absent, stale, malformed, or ambiguous evidence is
**untestable**. An unbound or compound claim is **human review required**. Neither
state carries a conclusive observation. A supported result is a historical
configuration observation, not verification of current configuration, network
reachability, live TLS enforcement, or authentication. Other claims and providers
are outside this slice.

ArchLucid associates the result with its source challenge. Conclusive outcomes
do not open another question for the same check. SecureNow retains the existing
deterministic stored-path fallback and writes the receipt to the existing explanation
JSON. The scoped report and its JSON attachment use the same validated result.
Reads reject mixed proof types, mismatched outcomes, and observations for a different
tenant, workspace, project, or path snapshot. Older proof-free inconclusive records
still work, while unrecognized or malformed proof is omitted.

## Verification gate

- The focused application tests cover both conclusive outcomes, missing evidence,
  ambiguous bindings, foreign evidence, and the absence of any finding promotion
  by the challenge. The scoped report tests cover all three receipt shapes.
- The focused provenance workflow must pass the three disposable SQL round trips
  and the HTTP report and download suite. A skipped SQL case does not satisfy the gate.
  Both the SQL and authenticated download lanes retain TRX evidence and require
  exactly one passing result for each of network, Shared Key, and TLS.
- The API change is the optional `storageMinimumTls` field on
  `InventoryFalsificationProbe`. The existing OpenAPI refresh workflow updates
  the committed snapshots and generated client types on the PR.
