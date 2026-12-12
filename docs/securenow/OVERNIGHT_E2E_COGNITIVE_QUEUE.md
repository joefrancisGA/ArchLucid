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
| 152 | Aspects-alert-routing-signal | #10788 |
| 151 | Aspects-alert-routing-criteria | #10780 |
| 150 | Aspects-composite-alert-rule | #10774 |
| 149 | Aspects-re-review-scope | #10771 |
| 148 | Aspects-alert-record | #10758 |
| 147 | Aspects-real-agent-failure-triage | #10750 |
| 146 | Aspects-prompt-variant-stats | #10716 |
| 145 | Aspects-agent-eval-perspective | #10715 |
| 144 | Aspects-recommendation-record | #10714 |
| 143 | Aspects-learning-operational-status | #10713 |
| 142 | Aspects-improvement-recommendation | #10712 |
| 141 | Aspects-advisory-contract | #10711 |
| 140 | Aspects-token-claims-diagnostic | #10710 |
| 139 | Aspects-operator-diagnostics | #10708 |
| 138 | Aspects-idp-diagnostics | #10707 |
| 137 | Aspects-admin-contract-list | #10706 |
| 136 | Aspects-branding-admin | #10705 |
| 135 | Aspects-evidence-hub-response | #10704 |
| 134 | Aspects-cloud-config-section | #10703 |
| 133 | Aspects-ask-response | #10702 |
| 132 | Aspects-mermaid-completeness-summary | #10699 |
| 131 | Aspects-mermaid-render-response | #10698 |
| 130 | Aspects-mermaid-preview-response | #10696 |
| 129 | Aspects-question-response | #10695 |
| 128 | Aspects-question-disposition | #10682 |
| 127 | Aspects-branding-presentation | #10671 |
| 126 | Aspects-path-detail | #10669 |
| 125 | Aspects-path-explanation | #10667 |
| 124 | Aspects-path-explanation-result | #10659 |
| 123 | Aspects-cut-point-summary | #10652 |
| 122 | Aspects-path-rank-summary | #10624 |
| 121 | Aspects-path-rank-detail | #10613 |
| 120 | Aspects-hypothesis-response | #10608 |
| 119 | Aspects-finding-lookup-request | #10607 |
| 118 | Aspects-mermaid-mode-preview | #10598 |
| 117 | Aspects-mermaid-identity-hints | #10592 |
| 116 | Aspects-mermaid-collapse-report | #10587 |
| 115 | Aspects-inference-questionnaire | #10585 |
| 114 | Aspects-diagram-peel-catalog | #10580 |
| 113 | Aspects-remediation-stream-page | #10577 |
| 112 | Aspects-finding-stream-page | #10576 |
| 111 | Aspects-audit-lineage-link | #10574 |
| 110 | Aspects-insight-signal-status | #10573 |
| 108 | Aspects-draft-elicitation-question | #10568 |
| 107 | Aspects-km-clarification-answers | #10567 |
| 106 | Aspects-share-list | #10566 |
| 105 | Aspects-seal-delta | #10565 |
| 104 | Aspects-identity-list-page | #10564 |
| 103 | Aspects-simulated-alert-outcome | #10562 |
| 102 | Aspects-rule-candidate-compare | #10561 |
| 101 | Aspects-noise-score-breakdown | #10558 |
| 100 | Aspects-run-tool-forensics | #10557 |
| 99 | Aspects-admin-deployment-status | #10556 |
| 98 | Aspects-admin-auth-diagnostics | #10540 |
| 97 | Aspects-evaluation-score | #10537 |
| 96 | Aspects-draft-reaper-batch | #10534 |
| 95 | Aspects-frontend-batch-0114 | #10533 |
| 94 | Aspects-effective-pack-set | #10531 |
| 93 | Aspects-coverage-assignments | #10530 |
| 92 | Aspects-findings-registers-bundle | #10528 |
| 91 | Aspects-adr-entry | #10517 |
| 90 | Aspects-posture-read-model | #10496 |
| 89 | Aspects-simulate-bulk-summary | #10491 |
| 88 | Aspects-env-catalog-request | #10488 |
| 87 | Aspects-recurrence-preview | #10472 |
| 86 | Aspects-executed-gov-snapshot | #10457 |
| 85 | Aspects-review-standards-snapshot | #10452 |
| 84 | Aspects-pack-assignment-snapshot | #10450 |
| 83 | E2E-sn-waves-standalone | #10443 |
| 82 | Aspects-committed-gov-snapshot | #10434 |
| 81 | Aspects-exam-state-resolution | #10426 |
| 80 | Aspects-generate-policy-pack | #10425 |
| 79 | E2E-sn-waves-empty | #10424 |
| 78 | Aspects-exam-elicitation | #10423 |
| 77 | Aspects-policy-pack-content | #10422 |
| 76 | Aspects-effective-resolution | #10419 |
| 75 | Aspects-lineage-rationale | #10418 |
| 74 | Aspects-approval-gate | #10417 |
| 73 | Aspects-drift-env-compare | #10416 |
| 72 | Aspects-gov-env-reviews | #10415 |
| 71 | Aspects-risk-register | #10413 |
| 70 | Aspects-adr-register | #10412 |
| 69 | E2E-sn-first-hour | #10411 |
| 68 | E2E-cognitive-qq | #10410 |
| 67 | Aspects-gov-dashboard | #10409 |
| 66 | Aspects-gov-conflict | #10405 |
| 65 | Aspects-gov-preview | #10394 |
| 64 | Aspects-dryrun-response | #10368 |
| 63 | Aspects-schema-key-node | #10367 |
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
| 155 | Aspects-threshold-recommendation-result | #10802 | `cursor/test-aspects-threshold-recommendation-result-deser-577a` |
| 154 | Aspects-threshold-recommendation-request | #10799 | `cursor/test-aspects-threshold-recommendation-request-deser-577a` |
| 153 | Aspects-rule-simulation-result | #10797 | `cursor/test-aspects-rule-simulation-result-deser-577a` |
| 152 | Aspects-alert-routing-signal | #10788 | `cursor/test-aspects-alert-routing-signal-deser-577a` |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| — | — | — | — | *(empty — add next row when scoped)* |

## Dequeue prompt (paste to Cloud Agent / timer)

See `scripts/agent/overnight-dequeue-prompt.txt`.
