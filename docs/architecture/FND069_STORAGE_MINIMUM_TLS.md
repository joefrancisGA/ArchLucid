# FND-069 Azure Storage minimum TLS verification

This slice independently verifies one exact claim: the configured minimum TLS
version for a specific Azure Storage account is 1.2. It does not test live TLS
handshakes, policy enforcement, network reachability, or any other resource type.

ArchLucid resolves the current run share and authorized inventory binding, uses the
deterministic observation in the existing publication gate, and repeats the scoped
check before persistence. A cached review cannot publish. Missing or contradictory
observations cannot be replaced by semantic model agreement. SecureNow requires a
cited inventory hop from the scoped path and substitutes a deterministic explanation
for model text making the covered claim. A verified configuration setting includes
the snapshot, resource row, capture time and verifier version. Other path inferences
are not established by this fact.

Only one matching in-scope Storage row and one recognized, non-redacted property in
a successful inventory capture no older than 24 hours can support the claim.
Unrecognized, stale, missing or ambiguous evidence is unverified. A known version
other than 1.2 contradicts the exact claim. This slice does not change provider
quarantine signals or certify any other decision-grade claims. FND-069 remains partial.

## Separate SecureNow Shared Key check

The same scoped Storage observation reader also supports the explicit
`allowSharedKeyAccess=false` claim in SecureNow path explanations. Only a typed
claim on a cited inventory hop, bound to one fresh Storage row, can produce the
deterministic configuration sentence. An explicitly enabled setting refutes the
claim. Missing, ambiguous, stale, or uncited data is untestable. In both negative
cases the model text is replaced with the stored-path summary. No live
authentication is tested and no provider quality decision changes. A linked
ArchLucid review can publish the narrowly worded configuration fact only after
a typed resource claim is verified against the authorized run's bound snapshot.
The publication boundary re-reads that binding and validates the same snapshot
before writing, without accepting a model's agreement or a cached proof.
An unlinked review cannot publish the claim. The receipt does not establish
network reachability, current configuration, or whether any request succeeds.

An AgentResult that states the explicit `allowSharedKeyAccess=false` setting in
key/value form is held even if its citation passes structural validation. Both
agent emission and direct result submission retain a review summary, not a
decision-grade assertion. A previously persisted AgentResult citation is also
insufficient at the decision-grade evidence boundary. Only the resource-bound
specialist path above can establish this configuration fact. Other AgentResult
claim families are outside this slice.
