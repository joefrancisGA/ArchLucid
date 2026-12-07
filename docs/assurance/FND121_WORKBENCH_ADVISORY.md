# FND-121 reviewed portfolio workbench advisory

The existing remediation factory summary now has an optional advisory. It reads one current independently signed review for the active project and delegated reader. It can show a feasible staged alternative within the reviewed model and required discovery side by side. It grants no approval, execution, or cloud access. An absent, expired, withdrawn, foreign, or mismatched review produces insufficient evidence.

## Provisioning a reviewed capture

- Configure `InfraEvidence:ReviewedPortfolioWorkbench` with `Enabled` and a dedicated, administrator-owned absolute `SpoolRoot`. Under `Scopes:<tenant N>:<workspace N>:<project N>`, configure `Enabled`, `KeyId`, and the designated review signer's P-256 `PublicKeyBase64`. Do not reuse the execution-review or operational observation signing key.
- Use the scoped signed-envelope format. Place the current envelope at `<SpoolRoot>/<tenant N>/<workspace N>/<project N>/<project N>.reviewed-portfolio.json`. Its signed payload is version 1 with purpose `archlucid.infra-evidence.reviewed-portfolio-workbench`, a UTC issue time, explicit delegated JWT actor keys, and the reviewed input.
- The input must include the independently reviewed proposal and its expected digest, the exact rebuildable graph and uncertainty capture pins, the bounded optimizer request, and UTC expiration no more than 30 minutes after issue. A request to the workbench supplies none of these values. Use a current reviewed capture and remove the envelope to withdraw it.

The workbench rebuilds the scoped graph from its existing evidence repositories and checks the capture digest against the signed expected pin. An exact policy mismatch before reading the graph or after solving withholds the plan. The workbench also rechecks the signed bytes and delegated grant before returning a result, so replacing or withdrawing the review during computation cannot present the old plan. These checks do not make the advisory atomic with later policy changes. This surface is separate from FND-122 plan execution review.

## Hosted staging acceptance

Owner tracking: **G-ASSURANCE-22** (engineering **FND-121** closed 2026-12-07). See [FND121_FND122_ENGINEERING_CLOSEOUT.md](FND121_FND122_ENGINEERING_CLOSEOUT.md).

Use an approved test slot, a pinned build SHA, a dedicated project, and a delegated QA identity granted by the signed review. Confirm the slot's deployed SHA, then read `GET /v1/infra-evidence/remediation-factory/summary` and open the corresponding workbench. The staged alternative and discovery gap must both be visible, with `authorizesExecution: false`. Remove the test envelope, repeat the read, and assert insufficient evidence with no staged alternative. Retain the build SHA, correlation IDs, and redacted status fields. Do not retain token, key, or signed payload contents.
