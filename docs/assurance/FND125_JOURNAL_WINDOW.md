# FND-125 normalized journal window

This read-only seam assembles and verifies a bounded contiguous sequence from the FND-124 journal. It preserves distinct transitions and their evidence, ignores duplicate diff deliveries, and rejects mismatched scope, a missing interval, unknown coverage, stale evidence and truncated pages. Identity, routing, deletion, policy and other changes that cannot be proved local still require wider analysis.

A valid window is not authority to reuse an earlier result. The production coordinator must validate the predecessor completion receipt, bind the verified window and resulting plan to the durable execution checkpoint, and use full recomputation whenever semantic equivalence has not been shown. Complete changed evidence can be fully recalculated. Incomplete target evidence must not become a definitive outcome.

After the FND-124 SQL gate, the versioned SecureNow coordinator uses the persisted ordered journal as an additional proof for the existing unchanged-inventory fast path. It pins the bound receipt in the durable plan, checks it again before publishing a reused result, and still requires the existing exact predecessor and inventory-equivalence checks.

This slice does not expand reuse to changed inventory. Complete changed or unverified journal evidence takes the full scoped path. An incomplete target still cannot produce a definitive result. Promoting change-specific selective execution requires [independent full-reference equivalence](FND086_INCREMENTAL_EQUIVALENCE.md) for every affected stage, not just reachable-path coverage. No new provider access, external event source, or cloud mutation.
