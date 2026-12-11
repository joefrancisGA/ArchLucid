> **Scope:** Serialized Cloud Agent queue for SecureNow path-scoped E2E and cognitive-load work; not full `ci.yml`, owner walk cohorts, or dequeue of parked rows without explicit unpark.

# Overnight E2E + cognitive-load work queue

**Purpose:** Serialized backlog for Cloud Agents, path-scoped Playwright, and `check_securenow_cognitive_load.py`. Not full `ci.yml`. Owner walks (M-311, M-315, etc.) stay out of scope.

**Rules**

- One row → one branch `cursor/<slug>-577a` → one PR to `master`.
- Verification: path-scoped jobs only (`ui-playwright-infra-diagrams-layout`, vitest, scoped `dotnet test`, cognitive-load Python script).
- Skipped SQL or skipped Playwright is not done.
- After push: subscribe this run to `subscribe_github_ci` for the head branch.

## Active (in flight)

| # | ID | Branch | Notes |
| --- | --- | --- | --- |
| — | — | — | — |

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 129 | Aspects-question-response | #10695 |
| 128 | Aspects-question-disposition | #10682 |
| 127 | Aspects-branding-presentation | #10671 |
| 126 | Aspects-path-detail | #10669 |
| 125 | Aspects-path-explanation | #10667 |
| 124 | Aspects-path-explanation-result | #10659 |
| 123 | Aspects-cut-point-summary | #10652 |
| 122 | Aspects-path-rank-summary | #10624 |
| 109 | Aspects-sponsor-portfolio-signals | #10572 |
| 62 | Aspects-posture-summary | #10365 |
| 61 | Aspects-effective-packs | #10358 |
| 60 | Aspects-resolution-deser | #10355 |
| 59 | Aspects-dryrun-runitem | #10351 |
| 58 | Aspects-density-resolver | #10338 |
| 57 | Aspects-portfolio-resolver | #10334 |
| 56 | Aspects-engine-mutate | #10330 |
| 55 | Aspects-trial-oid | #10303 |
| 54 | Aspects-tenant-bool | #10298 |
| 53 | Aspects-density-merger | #10291 |
| 52 | Aspects-engine-controls | #10282 |
| 51 | Aspects-trial-abuse | #10276 |
| 50 | Aspects-tenancy-slug | #10261 |
| 49 | Aspects-provenance | #10242 |
| 48 | Aspects-app-gov-snapshot | #10226 |
| 47 | Aspects-app-gov | #10208 |
| 46 | Aspects-0048 | #10191 |
| 40 | Aspects-next | **Trunk** `a32c818` + `4ecda4ca7a` (TEST-ASPECTS-0024/0025); verified scoped `dotnet test` 2026-12-08 |
| 39 | EL-CLI | #10098 |
| 44 | EL-6c | #10106 |
| 43 | EL-6b | #10095 |
| 42 | EL-3m | #10078 |
| 45 | Queue-sync | #10096 |
| 41 | EL-3l | #10075 |
| 38 | Housekeeping | #10067 + `FND_PR_10008_SUPERSEDED.md` |
| 36–37, 35, 3a–3k | Prior slices | See prior merges |

## Open PR (awaiting CI / merge)

| # | ID | PR | Branch |
| --- | --- | --- | --- |
| 147 | Aspects-real-agent-failure-triage | #10750 | `cursor/test-aspects-real-agent-failure-triage-deser-577a` |
| 146 | Aspects-prompt-variant-stats | #10716 | `cursor/test-aspects-prompt-variant-stats-deser-577a` |
| 145 | Aspects-agent-eval-perspective | #10715 | `cursor/test-aspects-agent-eval-perspective-deser-577a` |
| 144 | Aspects-recommendation-record | #10714 | `cursor/test-aspects-recommendation-record-deser-577a` |
| 143 | Aspects-learning-operational-status | #10713 | `cursor/test-aspects-learning-operational-status-deser-577a` |
| 142 | Aspects-improvement-recommendation | #10712 | `cursor/test-aspects-improvement-recommendation-deser-577a` |
| 141 | Aspects-advisory-contract | #10711 | `cursor/test-aspects-advisory-contract-deser-577a` |
| 140 | Aspects-token-claims-diagnostic | #10710 | `cursor/test-aspects-token-claims-diagnostic-deser-577a` |
| 139 | Aspects-operator-diagnostics | #10708 | `cursor/test-aspects-operator-diagnostics-deser-577a` |
| 138 | Aspects-idp-diagnostics | #10707 | `cursor/test-aspects-idp-diagnostics-deser-577a` |
| 137 | Aspects-admin-contract-list | #10706 | `cursor/test-aspects-admin-contract-list-deser-577a` |
| 136 | Aspects-branding-admin | #10705 | `cursor/test-aspects-branding-admin-deser-577a` |
| 135 | Aspects-evidence-hub-response | #10704 | `cursor/test-aspects-evidence-hub-response-deser-577a` |
| 134 | Aspects-cloud-config-section | #10703 | `cursor/test-aspects-cloud-config-section-deser-577a` |
| 133 | Aspects-ask-response | #10702 | `cursor/test-aspects-ask-response-deser-577a` |
| 132 | Aspects-mermaid-completeness-summary | #10699 | `cursor/test-aspects-mermaid-completeness-summary-deser-577a` |
| 131 | Aspects-mermaid-render-response | #10698 | `cursor/test-aspects-mermaid-render-response-deser-577a` |
| 130 | Aspects-mermaid-preview-response | #10696 | `cursor/test-aspects-mermaid-preview-response-deser-577a` |
| 129 | Aspects-question-response | #10695 | `cursor/test-aspects-question-response-deser-577a` |
| 128 | Aspects-question-disposition | #10682 | `cursor/test-aspects-question-disposition-deser-577a` |
| 127 | Aspects-branding-presentation | #10671 | `cursor/test-aspects-branding-presentation-deser-577a` |
| 126 | Aspects-path-detail | #10669 | `cursor/test-aspects-path-detail-deser-577a` |
| 125 | Aspects-path-explanation | #10667 | `cursor/test-aspects-path-explanation-deser-577a` |
| 124 | Aspects-path-explanation-result | #10659 | `cursor/test-aspects-path-explanation-result-deser-577a` |
| 123 | Aspects-cut-point-summary | #10652 | `cursor/test-aspects-cut-point-summary-deser-577a` |
| 122 | Aspects-path-rank-summary | #10624 | `cursor/test-aspects-path-rank-summary-deser-577a` |
| 121 | Aspects-path-rank-detail | #10613 | `cursor/test-aspects-path-rank-detail-deser-577a` |
| 120 | Aspects-hypothesis-response | #10608 | `cursor/test-aspects-hypothesis-response-deser-577a` |
| 119 | Aspects-finding-lookup-request | #10607 | `cursor/test-aspects-finding-lookup-request-deser-577a` |
| 118 | Aspects-mermaid-mode-preview | #10598 | `cursor/test-aspects-mermaid-mode-preview-deser-577a` |
| 117 | Aspects-mermaid-identity-hints | #10592 | `cursor/test-aspects-mermaid-identity-hints-deser-577a` |
| 116 | Aspects-mermaid-collapse-report | #10587 | `cursor/test-aspects-mermaid-collapse-report-deser-577a` |
| 115 | Aspects-inference-questionnaire | #10585 | `cursor/test-aspects-inference-questionnaire-deser-577a` |
| 114 | Aspects-diagram-peel-catalog | #10580 | `cursor/test-aspects-diagram-peel-catalog-deser-577a` |
| 113 | Aspects-remediation-stream-page | #10577 | `cursor/test-aspects-remediation-stream-page-deser-577a` |
| 112 | Aspects-finding-stream-page | #10576 | `cursor/test-aspects-finding-stream-page-deser-577a` |
| 111 | Aspects-audit-lineage-link | #10574 | `cursor/test-aspects-audit-lineage-link-deser-577a` |
| 110 | Aspects-insight-signal-status | #10573 | `cursor/test-aspects-insight-signal-status-deser-577a` |
| 108 | Aspects-draft-elicitation-question | #10568 | `cursor/test-aspects-draft-elicitation-question-deser-577a` |
| 107 | Aspects-km-clarification-answers | #10567 | `cursor/test-aspects-km-clarification-answers-deser-577a` |
| 106 | Aspects-share-list | #10566 | `cursor/test-aspects-share-list-deser-577a` |
| 105 | Aspects-seal-delta | #10565 | `cursor/test-aspects-seal-delta-deser-577a` |
| 104 | Aspects-identity-list-page | #10564 | `cursor/test-aspects-identity-list-page-deser-577a` |
| 103 | Aspects-simulated-alert-outcome | #10562 | `cursor/test-aspects-simulated-alert-outcome-deser-577a` |
| 102 | Aspects-rule-candidate-compare | #10561 | `cursor/test-aspects-rule-candidate-compare-deser-577a` |
| 101 | Aspects-noise-score-breakdown | #10558 | `cursor/test-aspects-noise-score-breakdown-deser-577a` |
| 100 | Aspects-run-tool-forensics | #10557 | `cursor/test-aspects-run-tool-forensics-deser-577a` |
| 99 | Aspects-admin-deployment-status | #10556 | `cursor/test-aspects-admin-deployment-status-deser-577a` |
| 98 | Aspects-admin-auth-diagnostics | #10540 | `cursor/test-aspects-admin-auth-diagnostics-deser-577a` |
| 97 | Aspects-evaluation-score | #10537 | `cursor/test-aspects-evaluation-score-deser-577a` |
| 96 | Aspects-draft-reaper-batch | #10534 | `cursor/test-aspects-draft-reaper-batch-deser-577a` |
| 95 | Aspects-frontend-batch-0114 | #10533 | `cursor/test-aspects-frontend-batch-0114-ae22` |
| 94 | Aspects-effective-pack-set | #10531 | `cursor/test-aspects-effective-pack-set-deser-577a` |
| 93 | Aspects-coverage-assignments | #10530 | `cursor/test-aspects-coverage-assignments-deser-577a` |
| 92 | Aspects-findings-registers-bundle | #10528 | `cursor/test-aspects-findings-registers-bundle-deser-577a` |
| 91 | Aspects-adr-entry | #10517 | `cursor/test-aspects-adr-entry-deser-577a` |
| 90 | Aspects-posture-read-model | #10496 | `cursor/test-aspects-posture-read-model-deser-577a` |
| 89 | Aspects-simulate-bulk-summary | #10491 | `cursor/test-aspects-simulate-bulk-summary-deser-577a` |
| 88 | Aspects-env-catalog-request | #10488 | `cursor/test-aspects-env-catalog-request-deser-577a` |
| 87 | Aspects-recurrence-preview | #10472 | `cursor/test-aspects-recurrence-preview-deser-577a` |
| 86 | Aspects-executed-gov-snapshot | #10457 | `cursor/test-aspects-executed-gov-snapshot-deser-577a` |
| 85 | Aspects-review-standards-snapshot | #10452 | `cursor/test-aspects-review-standards-snapshot-deser-577a` |
| 84 | Aspects-pack-assignment-snapshot | #10450 | `cursor/test-aspects-pack-assignment-snapshot-deser-577a` |
| 83 | E2E-sn-waves-standalone | #10443 | `cursor/e2e-sn-waves-empty-standalone-577a` |
| 82 | Aspects-committed-gov-snapshot | #10434 | `cursor/test-aspects-committed-gov-snapshot-deser-577a` |
| 81 | Aspects-exam-state-resolution | #10426 | `cursor/test-aspects-exam-state-resolution-deser-577a` |
| 80 | Aspects-generate-policy-pack | #10425 | `cursor/test-aspects-generate-policy-pack-deser-577a` |
| 79 | E2E-sn-waves-empty | #10424 | `cursor/e2e-sn-waves-empty-mock-577a` |
| 78 | Aspects-exam-elicitation | #10423 | `cursor/test-aspects-gov-examination-elicitation-deser-577a` |
| 77 | Aspects-policy-pack-content | #10422 | `cursor/test-aspects-policy-pack-content-deser-577a` |
| 76 | Aspects-effective-resolution | #10419 | `cursor/test-aspects-effective-gov-resolution-deser-577a` |
| 75 | Aspects-lineage-rationale | #10418 | `cursor/test-aspects-gov-lineage-rationale-deser-577a` |
| 74 | Aspects-approval-gate | #10417 | `cursor/test-aspects-gov-approval-request-deser-577a` |
| 73 | Aspects-drift-env-compare | #10416 | `cursor/test-aspects-gov-approval-drift-deser-577a` |
| 72 | Aspects-gov-env-reviews | #10415 | `cursor/test-aspects-gov-env-reviews-deser-577a` |
| 71 | Aspects-risk-register | #10413 | `cursor/test-aspects-risk-register-deser-577a` |
| 70 | Aspects-adr-register | #10412 | `cursor/test-aspects-adr-register-deser-577a` |
| 69 | E2E-sn-first-hour | #10411 | `cursor/e2e-sn-first-hour-mock-577a` |
| 68 | E2E-cognitive-qq | #10410 | `cursor/e2e-cognitive-load-question-queue-577a` |
| 67 | Aspects-gov-dashboard | #10409 | `cursor/test-aspects-governance-dashboard-deser-577a` |
| 66 | Aspects-gov-conflict | #10405 | `cursor/test-aspects-governance-conflict-deser-577a` |
| 65 | Aspects-gov-preview | #10394 | `cursor/test-aspects-governance-preview-deser-577a` |
| 64 | Aspects-dryrun-response | #10368 | `cursor/test-aspects-dryrun-response-deser-577a` |
| 63 | Aspects-schema-key-node | #10367 | `cursor/test-aspects-schema-key-node-deser-577a` |
| 62 | Aspects-posture-summary | #10365 | `cursor/test-aspects-architecture-posture-deser-577a` |
| 61 | Aspects-effective-packs | #10358 | `cursor/test-aspects-effective-policy-pack-deser-577a` |
| 60 | Aspects-resolution-deser | #10355 | `cursor/test-aspects-governance-resolution-deser-577a` |
| 59 | Aspects-dryrun-runitem | #10351 | `cursor/test-aspects-policy-dryrun-runitem-577a` |
| 58 | Aspects-density-resolver | #10338 | `cursor/test-aspects-insight-density-resolver-577a` |
| 57 | Aspects-portfolio-resolver | #10334 | `cursor/test-aspects-portfolio-recurrence-resolver-577a` |
| 56 | Aspects-engine-mutate | #10330 | `cursor/test-aspects-engine-controls-mutations-577a` |
| 55 | Aspects-trial-oid | #10303 | `cursor/test-aspects-trial-entra-oid-577a` |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| — | — | — | — | *(empty — add next row when scoped)* |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.
