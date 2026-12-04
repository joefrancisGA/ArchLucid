# Production root and /welcome First Load JS evidence — 2026-12-04

## Scope and status

The focused workflow completed successfully for the exact tested revision
[`9be036b640f845ab4a4829bdf0e579dc49fa0da9`](https://github.com/joefrancisGA/ArchLucid/commit/9be036b640f845ab4a4829bdf0e579dc49fa0da9).
The workflow's proof-branch revision is not treated as the product revision: the job explicitly checked out and asserted the pinned revision above before building the UI.

Sources:

- [workflow run 47222030523](https://github.com/joefrancisGA/ArchLucid/actions/runs/47222030523)
- [first-load job 144666497581](https://github.com/joefrancisGA/ArchLucid/actions/runs/47222030523/job/144666497581)
- [retained artifact 15801653210](https://github.com/joefrancisGA/ArchLucid/actions/runs/47222030523/artifacts/15801653210), GitHub SHA-256 `52d0656e6cd2668c951cbe0bb11e987a36260d5bf8964db4ffa21e036e5fe4ba`

## Measured result

The retained `route-bundle-stats.json` and `first-load-evidence.json` agree on both requested routes.

| Route | Measured uncompressed JS bytes | Reported KiB | Baseline KiB | Allowed regression tolerance | Delta | Result |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| `/` | 2,704,683 | 2,641.3 | 2,746.6 | 25 KiB | -105.3 KiB | Within budget |
| `/welcome` | 1,764,505 | 1,723.1 | 1,779.6 | 25 KiB | -56.5 KiB | Within budget |

The check reported zero routes over budget and zero missing routes.

## Budget provenance

The retained baseline file is byte-identical to
[`archlucid-ui/performance/first-load-js-baseline.v1.json` at the tested revision](https://github.com/joefrancisGA/ArchLucid/blob/9be036b640f845ab4a4829bdf0e579dc49fa0da9/archlucid-ui/performance/first-load-js-baseline.v1.json):
both have Git blob SHA `4a5e88d9b3b6c6cfce5ffe02c162f81200c4bc27`.
Its SHA-256 is `b1ec77ad69990b57a493c9e5e31341a2b57ae53fba8a8e72eef709d3e91beaad`.
No budget or tolerance was changed for this proof.

## Interpretation boundary

These values are the workflow's uncompressed First Load JavaScript file-byte measurements for the pinned build. They are not compressed transfer sizes, browser runtime memory, or field-performance telemetry. This record makes no claim for revisions other than the pinned tested commit.
