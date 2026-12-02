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

## Verified closeout

[Hosted run 46857317894](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894) tested checkout
`282a454e27cadd447a5f9af1ea6ea64f54a17258` from [PR #8850](https://github.com/joefrancisGA/ArchLucid/pull/8850).
The report, disposable-SQL, and authenticated report/download jobs passed. The
retained result archives were downloaded, matched to their GitHub SHA-256
digests, and checked against the exact case selector from that checkout.

| Lane | Retained results | ZIP SHA-256 |
| --- | --- | --- |
| [Disposable SQL](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894/artifacts/15591562371) | 4 passed, including exactly one for each of network, Shared Key, and TLS, plus the separate sealed-assessment case | `3ee5289d144eac3bf2954a753ad74c5fb9caa746eb0760de490e3e37661ddb0c` |
| [Authenticated report and download](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894/artifacts/15592816990) | 19 passed, including exactly one for each of network, Shared Key, and TLS | `43c627582a062ce438e045a7e23088fc86f0bc6b4441b1133caa1083b4d23e09` |

At closeout, the relevant implementation, SQL and result check were unchanged
from the tested checkout. The authenticated test file added a separate report
coverage test without changing the three required cases. This closes the
delivered read-only FND-070 scope, not broader evaluation of other claims and
providers or proof of current customer configuration. FND-069 and FND-071
retain their own closeout criteria.
