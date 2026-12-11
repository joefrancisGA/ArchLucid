> **Scope:** Runtime follow-up linked to [FND-008 runtime #10615](https://github.com/joefrancisGA/ArchLucid/issues/10615). Does not reopen FND-008 schema closeout or expand #10615. No new FND number — tracked as this assurance slice and GitHub issue **#10726**.

# NSG stateful change verification — new connections vs session containment

Azure NSGs are stateful: a deny rule blocks **new** connections while existing sessions may persist until they end ([Microsoft Learn — security rules](https://learn.microsoft.com/en-us/azure/virtual-network/network-security-groups-overview#security-rules)). ArchLucid must keep three axes distinct:

| Axis | Meaning |
| --- | --- |
| Rule readback | Later inventory shows the intended deny rule on the tested attachment. |
| New-connection verification | Trusted post-change evidence that a fresh connection on the tested path is blocked. |
| Session containment | Trusted post-change evidence that no in-scope sessions remain active after the change. |

Residual **path** exposure after an NSG rule change remains on **#10615**. This slice is only the stateful session vs new-connection boundary for `network.nsg*` remediation patterns.

## Acceptance (evidence → required result)

| Evidence | Required result |
| --- | --- |
| Deny rule read back, no connection evidence | Configuration verified only. Neither traffic claim is verified. |
| Fresh connection blocked on the tested path, existing sessions unknown | New connections blocked on that path. A containment finding stays open. |
| Fresh connection blocked, an in-scope session remains active after the change | Report both facts. No surface may summarize this as “access terminated.” |
| Trusted post-change evidence accounts for all sessions in the declared scope and confirms none remain active | Containment is eligible for closure through existing governance. Silence, partial telemetry, or one ended session does not qualify. |

## Implementation anchors

- Verifier: `NsgChangeRemediationVerificationEvaluator` (+ `RemediationInstanceVerificationEvaluator` inventory postconditions unchanged).
- Finding-disposition boundary: `NsgSessionContainmentFindingClosureGate` persisted as `nsgSessionContainmentClosureDecision` beside existing pilot closure JSON; composed in `RemediationVerificationCloseAuthorization`.
- Shared cross-product verdict JSON: `nsgChangeRemediationVerification` on remediation verify results; UI parser `archlucid-ui/src/lib/infra-evidence/nsg-change-remediation-verification-verdict.ts`; Ask guard `nsg-change-remediation-ask-verdict-guard.ts`.
- Supplemental session / connection evidence: finding metadata key `nsgChangeRemediation.supplementalEvidence.v1` (fixture-driven until owner-supplied attestations land).

## Out of scope

Live Azure mutation, session termination, new collectors, schema replacement, or full master CI.

Verify with focused `dotnet test` filters on `NsgChangeRemediation` and Vitest on `nsg-change-remediation-verification-verdict.test.ts`.