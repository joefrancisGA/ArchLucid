> **Scope:** Contributor-response plan for H2 rank **#31** — [2026 minimum elements for a software bill of materials](https://www.cisa.gov/resources-tools/resources/2026-minimum-elements-software-bill-materials-sbom) (CISA with NSA and FBI, July 2026). **Both** ArchLucid and SecureNow. Not legal advice and **not** a CISA SBOM conformity assessment.

# CISA 2026 SBOM minimum elements — response plan (rank #31)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`cisa-sbom-2026-min-elements-pin.json`](cisa-sbom-2026-min-elements-pin.json) · **Crosswalk:** [`CISA_SBOM_2026_EVIDENCE_CROSSWALK.md`](CISA_SBOM_2026_EVIDENCE_CROSSWALK.md)

**Related:** federal ingredient honesty in architecture intake — [`CANONICAL_FIRST_RUN_PATH.md`](CANONICAL_FIRST_RUN_PATH.md) · compare/drift — [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md).

## Decision

**Do** pin five **SBOM minimum-element themes** and explain how **sealed review packages** hold **customer-declared** ingredient and dependency narratives buyers can cite in procurement.

**Do** separate **Azure inventory/resource evidence** (SecureNow) from **application SBOM artifacts** (customer build pipelines).

**Do not** claim ArchLucid **generates SBOMs that satisfy CISA minimum elements**, **auto-discovers** all software ingredients, or **certifies** against the 2026 minimum-element publication.

## Do not (buyer copy)

- **Do not** imply a resource inventory export **is** an application SBOM.
- **Do not** merge CVE-only SecureNow findings with SBOM minimum-element satisfaction.
- **Do not** market hosted SBOM SPDX/CycloneDX emission unless a future authorized product slice ships with its own honesty tests.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Application SBOM production | Customer build / AppSec | Crosswalk + honesty tests |
| CISA element updates | GTM / security | Re-pin when CISA revises page |
| Declared dependencies in intake | Product | Manifest rows in sealed package |
| Live dependency scanning | Customer tooling | Out of scope for rank #31 |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_cisa_sbom_2026_min_elements_honesty`
- `python3 scripts/ci/check_doc_links.py`