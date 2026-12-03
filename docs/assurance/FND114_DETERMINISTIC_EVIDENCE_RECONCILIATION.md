> **Scope:** Deterministic reconciliation of authorized property assertions and explicit Azure Blob configuration controls. No resource mutation, public endpoint testing, or claim of effective connectivity.

# FND-114 — evidence reconciliation

The scoped reconciler uses the FND-113 detector and FND-112 authority policy. It retains the original report, follow-up reports and scoped evidence dependencies. It can return resolved, refuted, time-dependent, inconclusive or not testable. When versions disagree, source rank cannot hide the conflict. A verified scoped transition may explain disjoint versions without turning either period into a verdict for the other. Source authority only produces a value when its scope, evidence, permissions, provenance, schema and freshness requirements pass.

For Azure Storage account anonymous-access configuration, the propagation window applies only to a verified change of that exact property. [Microsoft documents up to 30 seconds](https://learn.microsoft.com/en-us/azure/storage/blobs/anonymous-read-access-configure). An optional explicitly supplied scoped read-only collector can reobserve current configuration. It does not get called for historical requests, unsupported properties, or stale requests. The collector has at most three attempts, an eight-second overall budget, and no further retry after permission denial. A current result from a follow-up carries a new as-of instant and does not replace the original report. There is no default live adapter or automatic probe registration.

The Azure Blob configuration evaluator uses canonical ARM identity and the existing Azure policy evidence freshness predicate. It requires the exact account/container pair within a verified coherent evaluation. Account and container gates are both necessary. A verified restricting inherited policy or effective network control cannot be ignored. An assignment or desired policy is not an effective restriction. A positive configuration result requires explicit evidence for each gate, including verified non-applicability where appropriate. This is a configuration result only. It neither establishes reachability nor evaluates the static website endpoint.

All contracts are internal to the application, with no API, persistence, or product rollout change. The scoped service is registered using the existing composition root. Callers still need to supply genuinely verified scoped receipts and a read-only adapter if they request current re-observation. No live Azure traffic was necessary for the fixtures.

## Verified engineering closeout

[#8475](https://github.com/joefrancisGA/ArchLucid/pull/8475) delivered this slice. The recorded verification on revision `b57c584fabdf5ec9db89ee8085158757c8ea6826` was an analyzer-enabled Host Composition Release build with zero warnings or errors and 66 passing focused tests. The cases cover version transitions, conflicting assertions, scope and permissions, bounded retries, historical isolation, and Azure Storage configuration hierarchy.

On master revision `fb28a9ebf18b215b3a51fbda333942361f76305d`, the four reconciliation implementation files and both focused test files match the verified revision byte for byte. The composition file differs only by the later FND-115 contradiction reporter and workflow registrations and their namespace import. The FND-114 service binding is unchanged. This documentation closeout reuses the recorded scoped verification and does not repeat CI.

The closeout applies only to internal scoped reconciliation and Azure Blob configuration evaluation. It does not claim live tenant collection, product rollout, or network reachability. Reporting and human adjudication (FND-115) and cross-product authority enforcement (FND-116) remain tracked separately.
