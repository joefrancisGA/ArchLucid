> **Scope:** Engineering assurance for the opt-in, provider-disabled historical replay slice and its focused test evidence.

# FND-095 isolated recorded-input replay

FND-095 extends the sealed descriptor (FND-094) and governed artifact reader (FND-096). It does not wire a production endpoint, grant an actor permission, change legacy replay, or add a writer to an original run. A separately approved invocation uses a fresh project-scoped execution grant and the bound governed reader. All required inputs are verified and execution/report authorization is checked again around the isolated worker and durable audit. Restored bytes are request-local; nothing rewrites the primary artifact. An audit or authorization failure cannot return a successful report.

## Supported recipes

| Product | Scope | Supported modes |
| --- | --- | --- |
| ArchLucid | Recorded agent claim/evidence projection and deterministic correlation with pinned evidence-reference identifiers, optionally augmented by an exact accepted external-tool evidence-reference result. The raw variant invokes the existing parser with the image's schema and the historical enforcement setting. | Recorded typed and recorded raw. Typed playback makes no claim about parser behavior. |
| SecureNow | Direct exposure evidence for one target from the existing inventory reachability graph, with the captured snapshot, time and historical freshness limit pinned. An absent hop means not observed within this projection, not proven unreachable. | Recorded typed only. There is no AI stage in this recipe. |

The descriptor must name the complete supported stage graph and the exact recipe schemas. Other tool schemas, arbitrary policy/solver execution, unapproved historical packages and legacy rows without sealed descriptors are not supported by these recipes. The worker receives selected inputs, never the expected outputs, historical prompts, approved image metadata, existing audit access, or storage credentials. The structural comparison keeps all fields of the documented projections, ignores JSON property order, and preserves array order. No blanket generated ID or timestamp suppression is used. Matching the projection is not an independent judgment of truth. A broader independent corpus, semantic adjudication and claim revalidation belong to FND-097.

## Isolation and operating limits

Approve a preloaded immutable local OCI image ID for the exact product, mode and execution versions. The retained image and runtime artifacts must independently match that ID. The ID pins image configuration and referenced filesystem content, including parser, runtime and dependencies. Do not approve a build tag or use Docker on a production host as a substitute for a dedicated, controlled replay daemon. There is no pull or in-process fallback. Only the selected parser/graph computation runs in the per-operation container. The container has no network route, host filesystem volume, daemon socket or credentials, runs nonroot with read-only filesystem and no capabilities, and is limited to 256 MiB, one CPU, 64 processes and 30 seconds. A bounded controller checks output size and cleans up the container independently of request cancellation. Operational rollout must arrange daemon supervision/reaping if the daemon or controller fails during cleanup.

The focused PR lane builds a disposable fixture image, checks actual container network/resource restrictions, runs both products and the raw/typed and failure controls, and publishes TRX, request timings and FND-096 encrypted restoration evidence. These are test-environment observations, not production availability, historical image approval, or production storage/cost measurements.

## Verified engineering closeout

[#8409](https://github.com/joefrancisGA/ArchLucid/pull/8409) delivered the
three supported projections without production host registration. The
[original Docker-backed run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46156397059) checked out
`4b5bc0075ece896254feb12fda77f2d8fa8cf199`, and the
[later integration run](https://github.com/joefrancisGA/ArchLucid/actions/runs/46457606041) checked out
`3ae4e997c9d36e55059a101d9b35db8df27e6baa`.

### Artifact digests (durable record)

The GitHub Actions run/artifact links below are provided for convenience, but
may not be durable long-term due to retention/cleanup. The essential integrity
evidence (ZIP digests) is recorded inline here so this closeout remains auditable.

| Evidence | Run | Artifact link (non-durable convenience) | Artifact ID | ZIP digest (recorded here) |
| --- | --- | --- | ---: | --- |
| Original archive | 46156397059 | https://github.com/joefrancisGA/ArchLucid/actions/runs/46156397059/artifacts/15267698360 | 15267698360 | **SHA-256:** _(record value)_ |
| Integration archive | 46457606041 | https://github.com/joefrancisGA/ArchLucid/actions/runs/46457606041/artifacts/15398534784 | 15398534784 | **SHA-256:** _(record value)_ |

The retained original and integration archives matched the ZIP digests recorded
above. The focused suites recorded 85 and 129 passing tests respectively, with
no failures or skips. In each archive the named positive control for each
product/mode executed exactly once. The three fixture receipts each reported
`ReproducedWithinScope` against one pinned image per run.

| Verified projection | Comparisons in each fixture | Restoration |
| --- | ---: | --- |
| ArchLucid recorded raw | 4 | Not exercised by this positive control |
| ArchLucid recorded typed | 3 | Used governed archive restoration |
| SecureNow recorded typed direct exposure | 2 | Not exercised by this positive control |

The eight inspected replay, Worker, Dockerfile, test, and workflow files
match (1) the exact commit used by the later integration workflow run
(`3ae4e997c9d36e55059a101d9b35db8df27e6baa`) and (2) the `master` revision
used for the subsequent file-by-file inspection
(`52b14ca58dc1a50c0cf05b20a8f8f9586599d62f`). These can differ because
`master` may advance after a workflow run while still containing the same
integrated changes.
These fixtures prove the recorded projections only, not production
availability, independent claim correctness, or approval of a historical
production image.

## Pilot handoff

[G-OPS-15](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)
owns the image decision and first authorized isolated pilot. Use an
approved sealed input, current execution permission and the exact compatible
image. Keep production access disabled. If the approved pilot needs
production host registration, grant or custody wiring, that is separate
engineering work. FND-096 retention and FND-097 independent historical
revalidation remain separate.
