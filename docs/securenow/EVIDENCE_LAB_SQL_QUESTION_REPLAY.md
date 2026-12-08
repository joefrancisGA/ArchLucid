> **Scope:** Internal SecureNow engineering SQL replay test documentation; not production deployment, customer-data authorization, or full security-path assurance.

# SecureNow Evidence Lab — SQL-backed replay integration (increment 3)

**Scope:** reusable engineering verification based on the existing SQL integration-test fixture. This is **not yet** a general-purpose offline CLI for the complete security-path/findings pipeline.

## What was added

\`ArchLucid.Persistence.Tests/InfraEvidence/SecureNowSqlOfflineQuestionReplayTests.cs\` runs a synthetic, schema-v2 Azure ZIP through **real SQL-backed** persistence and production SecureNow question generation:

1. Generate a unique synthetic Azure subscription/resource ZIP in memory (no customer or Azure calls).
2. Use \`SqlAzureExtractorPackageRepository\` to persist the package in the existing, migrated SQL *test catalog*.
3. Use \`SqlAzureInventorySnapshotRepository\` to persist the scoped pending snapshot header.
4. Invoke production \`AzureInventorySnapshotMaterializer\`, using production \`SqlCloudResourceIdentityDirectory\` and snapshot repositories.
5. Explicitly substitute a no-op post-materialization coordinator: **no security path engines run**, and this is recorded as a limitation, not a successful path replay.
6. Use production \`SecureNowQuestionDispositionService.ListQuestionsAsync\` backed by \`SqlSecureNowQuestionDispositionRepository\` to obtain actual SQL-backed inventory/diagram questions.
7. Compare question key, resource identity and evidence fingerprint to the earlier native ZIP replay, which is independent of SQL.
8. Prove that other tenant, workspace and project scopes cannot retrieve the snapshot or its generated question queue.

**Increment 3b (policy pack + dispositions):** the same suite also materializes a scoped project \`PolicyPack\`, published \`PolicyPackVersion\`, and enabled \`PolicyPackAssignment\` in SQL, resolves them through production \`EffectiveGovernanceLoader\`, emits the \`subscription-ownership@v1\` pack elicitation, and persists a code-only pack answer (\`AnswerText\` null) through \`SqlSecureNowQuestionDispositionRepository\`. A second \`ListQuestionsAsync\` reload and a direct SQL identity readback assert status, answer code, fingerprint, and audit history without HTTP.

**Increment 3c (inferred-connection confirm):** seeds a \`Proposed\` \`OperatorInferredConnection\` row in SQL, lists questions through \`SecureNowQuestionDispositionService\` with \`SqlOperatorInferredConnectionRepository\`, confirms through production \`OperatorInferredConnectionService.ConfirmAsync\`, and asserts the inferred compiler question disappears while the pack elicitation stays open. Scoped readback proves \`Confirmed\` status and blocks foreign-project access.

**Increment 3d (pack dismiss / not-ask-again):** seeds the scoped subscription-ownership pack elicitation, dismisses through production \`SecureNowQuestionDispositionService.IgnoreAsync\` (not-ask-again disposition), and asserts \`ListQuestionsAsync\` no longer emits that pack \`QuestionKey\` while SQL identity readback shows \`Ignored\` status, reason, and fingerprint. Foreign-tenant disposition readback and foreign-project list calls stay empty.

**Increment 3e (answer expiry transition):** answers the scoped subscription-ownership pack elicitation with a future \`ExpirationUtc\`, asserts an answered reload through \`ListQuestionsAsync\`, then advances \`ExpirationUtc\` in SQL past \`UtcNow\`. A subsequent \`ListQuestionsAsync\` relists the pack elicitation as \`Open\` (compiler no longer overlays the expired disposition) while SQL identity readback still shows the persisted \`Answered\` row and fingerprint.

**Increment 3f (multi-snapshot corpus negative scope):** materializes two scoped inventory snapshots for the same subscription in one project, proves each snapshot compiles a distinct single-question queue in-scope, and asserts a foreign project cannot read either snapshot detail or \`ListQuestionsAsync\` output for either snapshot id.

**Increment 3g (multi-snapshot dismiss question counts):** seeds policy-pack elicitation on a two-snapshot corpus (diagram + pack per snapshot), asserts matching open \`ListQuestionsAsync\` counts before dismiss, dismisses the pack from the first snapshot, then asserts both snapshots drop to the same reduced count with the pack \`QuestionKey\` suppressed (subscription-scoped disposition).

**Increment 3h (multi-subscription disposition isolation):** materializes two subscription snapshots in the same project, answers the pack elicitation on the first subscription, and asserts SQL identity readback on the second subscription stays empty while \`ListQuestionsAsync\` on the second snapshot still lists the pack as \`Open\`.

**Increment 3j (multi-subscription negative authorization):** extends the 3h corpus with tenant- and project-scoped negative controls: foreign-tenant disposition readback stays empty for the answered subscription, foreign-tenant \`ListQuestionsAsync\` on both snapshot ids returns no rows, and a foreign project cannot compile the still-open second-subscription queue.

**Increment 3k (multi-subscription answer question counts):** materializes two subscription snapshots, asserts matching open \`ListQuestionsAsync\` counts before pack answer, answers the pack on the first subscription only, then asserts the first subscription drops by one open question while the second subscription keeps the original count and still lists the pack as \`Open\`.

**Increment 3l (multi-subscription dismiss question counts):** same two-subscription corpus as 3k; dismisses the pack on the first subscription only and asserts the first subscription's open count drops by one while the second subscription keeps the pack elicitation and original count.

**Increment 3m (multi-subscription dismiss negative authorization):** extends the dismiss isolation corpus with tenant- and project-scoped negative controls mirroring increment 3j: dismissed pack rows stay tenant-scoped, foreign tenants cannot list either subscription queue, and a foreign project cannot compile the still-open second-subscription queue.

**Increment 3i (identical package replay):** materializes two separate package and snapshot rows from the same in-memory ZIP bytes (distinct ids, shared payload), seeds the scoped subscription-ownership pack, and asserts \`ListQuestionsAsync\` returns matching question keys, resource identities and evidence fingerprints on both snapshots.

The test suite uses the repository's existing \`SqlServerPersistenceFixture\`, whose SQL catalog is migrated by DbUp. It does not create a separate Azure collector, modify production question storage, accept risk, or mark a question resolved.

## Run this test

**CLI (increment EL-CLI):** validate the SQL template and run the scoped replay suite:

\`\`\`bash
export ARCHLUCID_SQL_TEST='Server=...;Initial Catalog=ArchLucidPersistenceTests;...'
python3 scripts/securenow/evidence_lab_sql_catalog.py validate-template
python3 scripts/securenow/evidence_lab_sql_catalog.py run-question-replay
python3 scripts/securenow/evidence_lab_sql_catalog.py run-disposable-coordinator
\`\`\`

\`validate-template\` rejects production/customer catalog name markers and requires a \`test\` substring unless the template targets \`master\` (disposable-catalog tests then create \`ArchLucidPersistenceTest_*\` catalogs and apply the same DbUp migration path). Skipped dotnet tests still mean **not done**.

Direct \`dotnet test\`:

\`\`\`bash
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~SecureNowSqlOfflineQuestionReplayTests' \
  --logger 'console;verbosity=normal'
\`\`\`

**Important:** This suite uses a real SQL integration-test fixture and **skips when no SQL Server is available**. A skipped test is not a passing SQL parity proof. When using a supplied SQL connection string, the user is responsible for pointing the existing fixture only at a disposable, nonproduction SQL test catalog. The fixture applies schema migrations. Never point it at customer or production resources.

No Azure credentials, interactive cloud logins, HTTP, paid models, CI manual triggers, or customer subscriptions are involved.

## What remains before full replay claims

The test intentionally does not execute the \`AzureInventorySnapshotPostMaterializeCoordinator\` security engines: privilege, intended reachability, toxic combination, capability-to-flow, shared-control blast radius, four-reality drift, ranking, cut-points or routing synchronization. It does not replay operational findings or historical policy versions beyond the scoped pack/disposition, pack dismiss, answer-expiry transition, multi-snapshot negative scope, multi-snapshot dismiss counts, multi-subscription disposition isolation, identical-package replay parity, and inferred-confirm cases above. Increment 3 covers inventory question generation only; increment 3b adds **versioned policy-pack elicitation plus persisted human dispositions**; increment 3c adds **SQL-backed inferred-connection confirm** that clears compiler questions without HTTP; increment 3d adds **SQL-backed pack dismiss** that suppresses re-elicitation while persisting \`Ignored\` disposition rows; increment 3e adds **SQL-backed answer expiry** that relists pack elicitation when \`ExpirationUtc\` has passed; increment 3f adds **multi-snapshot corpus negative scope** for foreign-project isolation across two snapshot ids; increment 3g adds **multi-snapshot before/after question counts** when pack dismiss applies across the corpus; increment 3h adds **multi-subscription disposition isolation** when one subscription is answered but a sibling subscription stays open; increment 3i adds **identical package replay** asserting matching question queues on two snapshots.

Next increments:
- Extend the SQL catalog CLI with per-stage run reports for full coordinator replay (beyond validate + scoped \`dotnet test\` wrappers).
- Invoke the full production post-materialization coordinator with its real engine graph, not the no-op, and report actual path/finding outputs and errors.
- Extend disposition replay on multi-subscription corpora with additional negative authorization tests.
- Add deterministic replay-of-same-package checks and complete before/after question counts on multi-subscription corpora.
- Keep existing sponsor/ROI correctness, tenant/project scoping, procurement and owner-gated HOLDs. Never auto-answer or suppress questions.

The separate RC43 stabilization track remains untouched.
