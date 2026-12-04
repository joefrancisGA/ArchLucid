# SecureNow receipt-backed posture ledger and trend

FND-126 and FND-127 implementation slice. Existing durable SecureNow analysis can append an observation after successful publication. The new work is scoped to the exact project and subscription under the already resolved tenant catalog. It is a five-second best-effort derived write and never changes the source analysis outcome or cloud state. No public route, baseline auto-adoption, historical backfill, notification, or promotion decision is added.

## What it measures

This projection counts exact inventory assets supported by retained intended-reachability path evidence. Overlapping paths to the same terminal asset count once and retain their individual citations. It is not a risk score, all-product posture, observed network connectivity, business criticality, or an ordinal severity sum. A future projection can add those dimensions using separately sealed sources without treating that change as observed deterioration.

The capture must have a matching successful durable job, retained inventory and exact historical receipt. It verifies path rows against that receipt before reading them and validates the canonical inventory binding. Missing resource lineage, conflicting target identity, insufficient path evidence or an unavailable coverage artifact prevents the count from being treated as complete. Positive support is retained separately from completeness, and an unverified source cannot be interpreted as an empty clean observation.

## Persistence and comparison

- The immutable key is scope, subscription, capture and a projection digest that binds algorithm, settings, capture and coverage versions. Exact replay is a no-op. Different bytes for the same key produce a conflict without updating the original. Observation history follows the existing inventory snapshot retention and deletion policy.
- Accepting a posture baseline requires an existing authorized Security inventory designation for the exact capture and subscription and binds it to a complete, versioned observation once. The binding is immutable. A later adoption uses a different designation ID. Historical results can still be computed against the former designation, and no current acceptance is guessed.
- Trend comparison uses effective capture time rather than replay or ingestion order. The current count and accepted-baseline delta use clearly comparable observations. A rolling net/rate additionally requires a sufficiently sampled window and two measured endpoints. The persistence value is an observed span above baseline, not proof of continuous state between collections. A missing, ambiguous, stale or model-incompatible point is not recovery. Output identifies newly exposed assets without inferring their criticality.

The focused workflow runs the projection and trajectory tests and requires the real append/replay/conflict/history test against disposable SQL Server. The runtime hook and SQL repository are scoped to SecureNow. No qualifying receipts or projections are produced by the offline acceptance harness. Product rollout, automatic designation, broad exposure classes and common-version re-expression are separate work.
