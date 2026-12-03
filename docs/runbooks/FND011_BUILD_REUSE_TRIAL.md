# FND-011 exact-checkout build reuse trial

The [December 3 sample](https://github.com/joefrancisGA/ArchLucid/pull/9124) recorded 31.97 runner minutes
for eight API and test-host compiles. Avoiding a build does not save all of that time: packaging,
upload, download and extraction consume resources too. The four downstream test groups must stay intact.
Exclude queue time, and do not use billed/runner-elapsed time in the calculation.

## Dry run against a trusted Release producer

No workflow triggers, gates, source authorization or SQL coverage are changed by this trial.
Start with a Release build from the **identical checked-out merge commit**, not merely a PR branch
or the same PR head ID. Bind the artifact to the approved producer run, exact configuration,
SDK and platform. A manifest hash binds bytes, not a producer identity or an entitlement to execute them.

The central corset is not a universal producer. It does not publish its archive when focused PR
execution is selected. A missing or mismatched artifact means keep the standalone Release build.
Do not fetch artifacts from an untrusted PR or allow a user-supplied manifest to authorize execution.

After building the API test host in Release, bind and check the unpacked output with:

```bash
host=ArchLucid.Api.Tests/bin/Release/net10.0
manifest=/tmp/fnd011-release-host.json
git_checkout="$(git rev-parse HEAD)"
dotnet_sdk="$(dotnet --version)"
python3 scripts/ci/probe_fnd011_build_reuse.py witness \
  --directory "$host" --checkout "$git_checkout" --sdk "$dotnet_sdk" --platform linux-x64 --manifest "$manifest"
python3 scripts/ci/probe_fnd011_build_reuse.py verify \
  --directory "$host" --checkout "$git_checkout" --sdk "$dotnet_sdk" --platform linux-x64 --manifest "$manifest"
```

Use the actual platform when it is not Linux x64. The command does not unpack or execute an artifact.
On the consumer, obtain the checkout, SDK and platform from that consumer independently.

Run the existing four workflow commands and use one TRX for each. The three persisted SQL groups
must use disposable SQL. For a complete comparison, repeat the same commands against the standalone build
and against the unpacked verified output, and compare exact test selections, all passed results, and
observed build versus pack/verify/transfer/restore elapsed times.

```bash
python3 scripts/ci/verify_fnd011_suite_trx.py \
  --controller controller.trx --two-tenant two-tenant.trx --persisted persisted.trx --enabled enabled.trx
```

The checker reconciles all four named invocations and their exact selected test classes. It rejects missing,
empty, skipped, aborted, duplicate, foreign, or internally inconsistent result groups. This is not a
fixed test-count lock on individual cases and is not enabled as a merge gate.
