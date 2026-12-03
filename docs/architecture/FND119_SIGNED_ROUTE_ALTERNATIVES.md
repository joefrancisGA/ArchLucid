# FND-119 signed route alternatives

The existing Storage public-access and private DNS previews can use a separately authorized route-set attestation. It can describe a verified public path, a verified independent private path, an observer-excluded selected resolver, and whether the observer accounted for all routes in a bounded search. The API never initiates observations or accepts assertions through HTTP. Data from a generic relationship, endpoint configuration, or a successful collection cannot substitute for the attestation.

## Trust boundary

The independent observer is responsible for verifying actual traffic, effective DNS and access from the exact named client to the exact datastore, and for documenting the bounded route search. It may attest public-only only after observing the public route and ruling out private alternatives for that exact workload, environment and window. A positive alternate route does not assert that other routes are absent. For the selected resolver, the existing independently verified private flow remains the source of a positive selected-link observation. A conflicting exclusion cannot promote an outcome. Missing and incomplete observations remain unknown. This reader is not a probe or an exhaustive live route detector.

Provision `SecureNow:OperationalRouteSetEvidence` globally and at the exact tenant/workspace/project. Use a dedicated P-256 key distinct from the private-flow and continuity keys. The API has read-only access to the independently owned spool. The filename is `<snapshot N>.route-set.json` under the existing tenant/workspace/project layout, using the same signed-envelope encoding. The authenticated payload has purpose `archlucid.securenow.operational-route-set`, schema version 1, an issuance time, and the `OperationalRouteSetReceipt` structure. The application binds it to the exact capture version, service, environment, interval, client, target and selected association. Only sensitive-data-free proof digests surface in the preview.

## Evidence and closeout

The isolated source-backed proof compiled the real private reader, route-set reader, bounds and controller adapter against the existing Release dependencies. It passed 15 cases including wrong signature, reused key, disabled project, cancellation, a symlink, stale and malformed facts. The retained controller fixture adds eight cases for both authorized previews, selecting public-only, independent-private and unavailable evidence. Broader hosted and staging verification must be recorded separately.

The owned Azure staging prerequisite remains independent: an authorized observer must obtain the appropriately scoped observations from the named fixture workload without changing the controls being modeled. Local signed spool fixtures are not live Azure evidence or a service-continuity guarantee.
