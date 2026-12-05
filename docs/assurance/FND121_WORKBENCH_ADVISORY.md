# FND-121 reviewed portfolio workbench advisory

The existing remediation factory summary now has an optional advisory. It reads one current independently signed review for the active project and delegated reader. It can show a feasible staged alternative within the reviewed model and required discovery side by side. It grants no approval, execution, or cloud access. An absent, expired, withdrawn, foreign, or mismatched review produces insufficient evidence.

## Provisioning a reviewed capture

- Configure `InfraEvidence:ReviewedPortfolioWorkbench` with `Enabled` and a dedicated, administrator-owned absolute `SpoolRoot`. Under `Scopes:<tenant N>:<workspace N>:<project N>`, configure `Enabled`, `KeyId`, and the designated review signer's P-256 `PublicKeyBase64`. Do not reuse the execution-review or operational observation signing key.
- Use the scoped signed-envelope format. Place the current envelope at `<SpoolRoot>/<tenant N>/<workspace N>/<project N>/<project N>.reviewed-portfolio.json`. Its signed payload is version 1 with purpose `archlucid.infra-evidence.reviewed-portfolio-workbench`, a UTC issue time, explicit delegated JWT actor keys, and the reviewed input.
- The input must include the independently reviewed proposal and its expected digest, the exact rebuildable graph and uncertainty capture pins, the bounded optimizer request, and UTC expiration no more than 30 minutes after issue. A request to the workbench supplies none of these values. Use a current reviewed capture and remove the envelope to withdraw it.

The workbench rebuilds the scoped graph from its existing evidence repositories and checks the capture digest against the signed expected pin. Results are based on the reviewed graph, estimates, scenarios, and policies, not a claim about unmodeled or later conditions. This surface is separate from FND-122 plan execution review.
