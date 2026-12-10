> **Scope:** Contributor — JWT-scoped HTTP reads for FND-151–155 attacker-state routes over seeded inventory paths.

# FND-151 slice 3 — attacker-state HTTP integration

## Scope delivered

- `AttackerSecurityStateTraceHttpTests` exercises all five `GET …/attacker-state-*` routes on the Jwt-local signing host with a validated inventory RBAC path repository stub.
- Asserts **`authorizesExecution: false`** on every OK payload and pins representative `met` / `supported` / `model-supported` fields.
- Missing path returns **404** (concrete repository; avoids Moq default-interface pitfalls on `TryGetByIdInScopeAsync`).

## Still open

- SQL-backed path seeding in integration tests.
- FND-154 branching search and nonzero `ReusedStateCount`.

## Verification

- `AttackerSecurityStateTraceHttpTests`