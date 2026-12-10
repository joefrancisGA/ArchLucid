> **Scope:** Contributor — hosted promotion pin for symbolic FND-156 suite integrity.

# FND-156 slice 3 — hosted promotion pin

## Scope delivered

- `scripts/assurance/regression-evidence/fnd156-stateful-authorization-pin.json` pins `suiteSha256` for `tests/assurance/fnd156/symbolic-worlds.json` with `promotionAuthorized: false`.
- `Fnd156StatefulAuthorizationPromotionPinTests` fails CI when the fixture drifts without updating the pin.

## Still open

- Binding pin updates to release-custody promotion workflows (compare remains advisory).

## Verification

- `Fnd156StatefulAuthorizationPromotionPinTests`
- `.github/workflows/fnd156-stateful-authorization.yml`