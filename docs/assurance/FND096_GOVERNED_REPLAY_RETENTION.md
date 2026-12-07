> **Scope:** FND-096 governed artifact availability, read-only restoration and fixture evidence. No production retention schedule, legal-hold administrator policy or historical replay execution is enabled here.

# Governed historical replay retention

FND-094 pins exact artifact bytes, source scope and stage/attempt lineage. FND-096 intersects those requirements with a separately approved, versioned project retention matrix. A configured row names the replay mode and artifact role, maximum age, archive eligibility, and exact-raw or derived handling. Independent witnesses bind the current grant, policy revision, authorized placement, artifact lifecycle, original hard expiry, durability and erasure-index coverage. No omitted or revoked rule authorizes an artifact read.

## Reuse and lifecycle

| Existing boundary | How it is used |
| --- | --- |
| Authority bundles and captured SecureNow evidence | The FND-094 scoped artifact-reader path is the primary/recovery adapter boundary. Preserve authority manifest and snapshot identities. A reviewed adapter, not a caller URI, resolves the recorded artifact. |
| Historical AI traces and regional storage | Current tenant region and independently attested effective store region, encryption at rest and replay purpose must match. Use existing forensic authorization and prompt redaction. A typed result can be eligible independently of raw bytes; a redacted copy or inline truncated trace does not become exact. |
| Checkpoints and intermediate caches | Durable retention is explicitly required before any retained bytes are released. The descriptor ignores an evicted optional cache; if the checkpoint is required, an optional cache cannot satisfy it. |
| Tenant erasure and legal holds | Use the existing uncached tenant lifecycle lookup on every authorization check. Tenant quarantine or suspension denies reads, even when held. An artifact hold can preserve a copy for authorized handling without lifting the read expiry or an erasure approval. Existing erasure/retention owners retain scheduling and deletion authority. |
| Existing append-only audit | Record a scoped, opaque completed-erasure marker only when the owning erasure process and retention policy permit. Marker identity is stable across reclassification and run references to the same scoped artifact id. Record verified-for-use events without raw payloads, locators or policy secrets. Durable audit failure withholds any staged bytes. |

A current decision source must guarantee continuous marker coverage through the last possibly accessible primary, recovery or cached copy. The SQL lookup uses the scoped primary and committed reads, not the audit list cache or replica. Unsupported backends cannot claim a negative marker check. With incomplete index coverage, no active project/grant, unknown lifecycle, non-durable storage, missing placement, or stale policy, the reader stops. Artifact metadata must not re-enable an erasure completed in the existing authority. A hold controls preservation only. An explicit erase approval denies reads before completion; a recorded completion is reported as erased. Archived bytes do not restart the retention clock. Both the original age limit and hard expiry must still permit reading.

## Restore and assessment

Only an authorized missing primary can use a separately attested archive, when the rule allows it. Tampered, incompatible, redacted, unauthorized and erased inputs never silently fall back. The restore reader stages bounded bytes, compares the original project/run identity, role, schema, stage and attempt, length, and the original FND-094 SHA-256. It rechecks the current decision, scope and erasure journal before fallback, after staging, and after durable audit, before releasing bytes. This is a request-scoped recovery read. It never repopulates primary storage or overwrites the historical chain. Bytes already returned under an earlier valid authorization cannot be recalled.

The governed reader feeds the unmodified FND-094 readiness logic. Its output distinguishes exact from unknown, missing, derived, redacted, truncated, expired, erased, tampered and incompatible content. It does not substitute new inputs. The adapter for fresh artifact grants and placement/marker coverage must be wired to the existing authoritative controls before production adoption; this slice does not assert that all existing product stores supply those receipts or deploy a TTL, purge, backup, or scheduler.

## Reproduce the evidence

```bash
FND096_RESTORE_EVIDENCE=/tmp/fnd096-restore.json \
  dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~HistoricalReplayRetentionTests'
```

The focused lane includes FND-094 and adjacent product replay tests. The non-memory restore fixture writes a real encrypted envelope through the existing scoped local-file blob store and retrieves the original bytes through the governed archive path. The report records the elapsed microseconds, archive reads, original payload bytes and encrypted stored bytes. Optional `FND096_USD_PER_GIB_MONTH` estimates one fixture object's monthly storage at an explicitly supplied rate; without a rate the report records unknown pricing. This is not a provider bill, nor a verification of production Azure encryption, residency, backup configuration or lifecycle scheduling. FND-095 owns restricted execution and FND-097 owns independent historical equivalence.

## Verified engineering closeout

The governed reader and scoped erasure journal shipped in
[#8402](https://github.com/joefrancisGA/ArchLucid/pull/8402). The
[original focused run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46153460164) checked out
`c8644b7ffc75b90324bcc5ea82dfcaf249c4403a`. The
[later integration run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46457606041) checked out
`3ae4e997c9d36e55059a101d9b35db8df27e6baa`. Both retained archives
([original](https://github.com/joefrancisGA/ArchLucid/actions/runs/46153460164/artifacts/15266686537) and
[integration](https://github.com/joefrancisGA/ArchLucid/actions/runs/46457606041/artifacts/15398534784)) matched their published ZIP
digests. The suites recorded 51 and 129 total passes, respectively, with
no failures or skips. Each contained 20 distinct passing retention cases.

Both receipts recorded recovery of the exact 15 original bytes from a
60-byte encrypted local-file envelope with one archive read. The original
and later runs reported about 6.44 ms and 8.16 ms for this fixture. No
storage price was supplied. The six inspected policy, reader, authority,
journal, store and test source files match the later tested revision on
`main` at `7054a0d7bdee12117dd6e7915d86ad9151cca2d4`. This proves the fixture behavior, not a
production storage or erasure operation.

## Remaining production engineering

The `IHistoricalRetentionAuthority` decision port and erasure journal are
in place. The reviewed source does not provide a registered production
decision adapter or an integration that emits a historical completion
marker from the owning erasure process. Do not wire the fixture authority
or treat an audit lookup as evidence that every accessible copy is covered.

| Dependency to identify for the approved target | Engineering acceptance |
| --- | --- |
| Policy and grant authorities for the selected product, project and replay mode | Bind the current actor and artifact grant and approved retention revision to the original expiry. Deny missing, stale or revoked decisions. |
| Authoritative primary and archive placement and copy inventory | Resolve the original scoped artifact only through the approved store mapping. Attest region, encryption, durability and purpose for the relevant copies. An optional cache is not durable storage. |
| Existing erasure owner and coverage witness across accessible copies | Reuse the scoped committed-primary audit lookup and append completion only from the authorized erasure process after its completion receipt. Incomplete coverage is unknown and blocks the read. A hold can preserve but cannot authorize access or extend expiry. |

Once those authorities are identified, implement and register the
adapter for that narrow target and verify it against the intended
deployment. Do not introduce a parallel grant ledger or erase, backfill,
or restore production data as part of this closeout. The non-production
field validation belongs to [G-OPS-15](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution).
Production authority naming and wiring authorization belong to **[G-OPS-21](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)** (active **FND-096** row transferred 2026-12-07).
