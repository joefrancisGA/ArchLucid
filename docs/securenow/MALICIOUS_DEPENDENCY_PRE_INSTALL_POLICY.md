# Malicious dependency pre-install policy (#8180)

Opt-in CI gate distinct from post-install detection.

## Modes

| Mode | Behavior |
|------|----------|
| `Audit` | Record decisions without blocking assess-ingest |
| `Block` | Stop assess-ingest when a verified malicious version is resolved and no reviewed exception applies |

## API

- `POST v1/operational-security/malicious-dependency/assess-ingest` with optional `preInstallPolicyMode` and `preInstallExceptions`.
- `POST v1/operational-security/malicious-dependency/pre-install-gate` for evaluation-only.

Exceptions require `reviewedBy` and future `validUntilUtc`.
