# SecureNow beta — human / staging witness checklist (#5367)

Use **after** `docs/securenow/BETA_EVIDENCE_MATRIX.json` records observed results. This checklist does **not** authorize Azure mutation from the repo.

## Before inviting pilot sponsors

- [ ] Real Azure Reader collection attempted with documented consent and scope; partial collection remains visible in UI/API.
- [ ] Operator can open a ranked finding, inspect cited hops, and trace to source references.
- [ ] Advisory remediation only; attested external change documented; **later** successful snapshot captured.
- [ ] Postcondition verification shows **Verified** only with substantive next-snapshot evidence — not disappearance after lost collection.
- [ ] Negative cross-tenant and wrong-workspace authorization probes executed in staging (not fixtures).
- [ ] Rollback, on-call, security/privacy, and sponsor approval paths documented in `docs/securenow/CONTROLLED_PILOT_OFFER.md`.

## Prohibited claims

- Do not mark matrix rows **PASS** from CI smoke alone.
- Do not claim live Azure validation based on fixture tests.
- Do not merge security-sensitive PRs with failing required checks (#5390).
