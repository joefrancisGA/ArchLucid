# FND-150 second-order risk and post-remediation assurance

This offline suite separates baseline risk, forecast deltas and revalidated observations. It does not change a customer environment, exercise an actual outage, approve an action or authorize promotion.

## Independent cases

| Family | Independently reviewed result |
| --- | --- |
| Shared identity | Two privileged grants are removed, but replacing separate identities with a narrowly scoped shared identity introduces one failure that disrupts both protected services. Current evidence supports the binding, but a stale fallback assertion does not establish recovery. |
| Common control plane | Two different gateways inherit one upstream failure through a transitive dependency. Foreign-scope, unauthorized, wrong-generation, future, and absent observations cannot verify the binding. |
| Independent vs. correlated redundancy | Identical replica counts exhibit different behavior. Independent failover survives, a shared domain takes down both consumers, and incomplete topology or an unknown node state prevents definitive claims. An independent case also supplies positive failover and absence evidence. |
| Privilege concentration | The count of privileged grants stays constant while one principal gains control of both protected scopes. A static availability result does not cancel that privilege risk. |
| Compound remediation | Each isolated change fits the one-outage bound. The combined state creates a common fault that exceeds it. The timeline also removes an earlier dependency so an incremental evaluation cannot silently carry it over. |
| Transient rollout | An intermediate state exceeds the bound even though the proposed settled state does not. Conflicting post-change control observations remain unknown, fresh positive evidence establishes the control, and an unexpected verified binding can block an otherwise favorable forecast. |

The checked-in fixture has separate handwritten outputs for availability under each contingency, privileged grants and concentrations, and forecast and post-change decisions. Its full reference enumerates the bounded FND-123 operational worlds. The incremental test producer alone receives patches and propagates invalidation through both old and new edges, including when a dependency is removed. The independently written reference and the test-only producers must agree. The native test also sends the complete-topology projections to the existing .NET FND-123 runtime and compares every availability verdict, outage bound and applicable existing native safety verdict. The native adapter cannot represent incomplete topology. The Python comparison explicitly treats such cases as unknown. Neither test validates a production second-order pipeline or approval path.

## Evidence and decision boundaries

- Outage claims refer only to named critical services and a specified reviewed fault. A shared-failure claim requires at least two such services to be known available nominally and known unavailable under the same fault. Lack of a claim is not proof of independence with incomplete evidence.
- Privilege concentration is a modeled privileged principal with grants over more than one specified service scope. It is not a prediction of compromise. No failure probabilities are estimated.
- The delta partitions known claims into introduced, removed and retained, and keeps unresolved transitions separate. An unresolved transition cannot be scored as a removal.
- A newly excessive outage count or a new privilege concentration blocks the forecast. Unknowns hold it. Eligibility is only for this bounded modeled review and does not authorize rollout. The post-change decision is separate and never erases a blocked forecast. An unexpected binding or known failed control blocks it. Missing, ambiguous, stale or mismatched observations hold it.
- A synthetic evidence row must match the proposed frame, generation, check, scope and bounded timing and be explicitly authorized. Conflicting rows are unknown. A verified dependency is evidence of linkage, not of an outage in production. Actual release verification requires separately authorized evidence and custody.

## Run the receipt comparison

The reviewed [fixture](../../tests/assurance/fnd150/second-order-worlds.json) pin is `7babe597a100a5e813633ebce9d2d8363425ef598691847e12d60434b9f1232c`. Suite and receipt pins use canonical FND-078 JSON. Generate one input-only request per product and mode:

```sh
runner=scripts/assurance/evaluate_second_order_risk.py
cases=tests/assurance/fnd150/second-order-worlds.json
for product in ArchLucid SecureNow; do
  for mode in full incremental; do
    python "$runner" --suite "$cases" --suite-sha256 "$REVIEWED_PIN" \
      --release-sha "$CANDIDATE_SHA" request --product "$product" --mode "$mode" > "$product-$mode-request.json"
  done
done
python "$runner" --suite "$cases" --suite-sha256 "$REVIEWED_PIN" --release-sha "$CANDIDATE_SHA" compare \
  --receipt ArchLucid-full.json "$AL_FULL_PIN" --receipt ArchLucid-incremental.json "$AL_INCREMENTAL_PIN" \
  --receipt SecureNow-full.json "$SN_FULL_PIN" --receipt SecureNow-incremental.json "$SN_INCREMENTAL_PIN"
```

A receipt echoes `schemaVersion`, `scope`, `suiteSha256`, `releaseSha`, `product` and `mode`. Each `worlds` row has `worldId` and `frames`. A frame includes `id`, the predicted `impact`, `delta`, `predictionGate`, separately qualified `observed` checks, and `postChangeGate`. See the reviewed fixture and test-only producer for the exact report vocabulary. Pins bind bytes and do not authenticate a publisher.

Architecture-run product receipts use a separate export scope (`fnd147-second-order-architecture-run-export`) via **`GET/POST …/second-order-risk-assurance-receipt/offline-export`**, the **`fnd147-second-order-offline-export`** stdin CLI, or (when owner-authorized) the run ZIP export query **`includeFnd147SecondOrderOfflineExport`** + **`releaseSha`** on **`…/reviews/{runId}/export`**; validate with `evaluate_second_order_risk.py validate-export` (not synthetic `compare`).

The report counts missed adverse changes, false shared-failure or privilege concentration claims, and unsupported eligible verdicts separately per world and run. These are scoped claim counts at synthetic checkpoints, not distinct incidents or production rates. A material mismatch blocks, absent receipts are insufficient, and malformed or unpinned inputs are invalid. Exit codes are 0 for advisory match, 1 for hold or block, and 2 for invalid. Require actual FND-146–149 candidate receipts and focused regression evidence before promotion; the pinned component receipt is [`fnd146-149-engineering-receipt.json`](../../scripts/assurance/regression-evidence/fnd146-149-engineering-receipt.json). Mounted product consumers (remediation factory second-order advisory and signed planning source) use TRX reconciliation: plan [`fnd146-150-mounted-review-plan.json`](../../scripts/assurance/regression-evidence/fnd146-150-mounted-review-plan.json), receipt [`fnd146-150-mounted-review-receipt.json`](../../scripts/assurance/regression-evidence/fnd146-150-mounted-review-receipt.json), recorder `record_fnd146_150_mounted_receipt.sh` (see [`FND146_FND150_ENGINEERING_CLOSEOUT.md`](FND146_FND150_ENGINEERING_CLOSEOUT.md)). Passing this harness does not itself authorize promotion.
