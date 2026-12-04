# FND-125 normalized journal window

This read-only seam assembles and verifies a bounded contiguous sequence from the FND-124 journal. It preserves distinct transitions and their evidence, ignores duplicate diff deliveries, and rejects mismatched scope, a missing interval, unknown coverage, stale evidence and truncated pages. Identity, routing, deletion, policy and other changes that cannot be proved local still require wider analysis.

A valid window is not authority to reuse an earlier result. The production coordinator must validate the predecessor completion receipt, bind the verified window and resulting plan to the durable execution checkpoint, and use full recomputation whenever semantic equivalence has not been shown. Complete changed evidence can be fully recalculated. Incomplete target evidence must not become a definitive outcome.

This draft is stacked on FND-124. It does not change execution, register a new event source, prune paths, or enable selective reuse in production. That wiring follows the exact FND-124 mounted SQL and merge gate and the [independent equivalence suite](FND086_INCREMENTAL_EQUIVALENCE.md).
