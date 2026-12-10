> **Scope:** Contributor-reference evidence crosswalk for CISA 2026 SBOM minimum elements. Both product lines. Not legal advice.

# CISA 2026 SBOM minimum elements — evidence crosswalk (rank #31)

**Pin:** [`cisa-sbom-2026-min-elements-pin.json`](cisa-sbom-2026-min-elements-pin.json) · **Plan:** [`CISA_SBOM_2026_MIN_ELEMENTS_RESPONSE_PLAN.md`](CISA_SBOM_2026_MIN_ELEMENTS_RESPONSE_PLAN.md)

| Theme | CISA intent (paraphrase) | ArchLucid | SecureNow | Honest limit |
| --- | --- | --- | --- | --- |
| `minimum-elements-refresh-2026` | Updated minimum elements after 2025 comment period | Pin holds publication for GTM; no element-by-element control matrix in product | Same — metadata for buyer conversations | Not NTIA validator |
| `ingredient-rows-in-sealed-package` | Buyers ask which ingredients can be pointed to | Intake and manifest rows for declared components, libraries, and third-party services — [`CANONICAL_FIRST_RUN_PATH.md`](CANONICAL_FIRST_RUN_PATH.md) | Captured Azure resources are **infrastructure** ingredients, not app package SBOMs | Customer authors SPDX/CycloneDX elsewhere |
| `customer-declared-not-scanner-sbom` | SBOM quality depends on supplier/build truth | Compare/drift highlights changed declarations — [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) | Inventory capture does not crawl container layers for packages | No passive SBOM discovery |
| `securenow-inventory-as-ingredient-context` | Supply chain and cloud dependencies matter | Architecture diagrams link to manifest rows | [`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md) path context for exposed dependencies | Path rank ≠ SBOM completeness score |
| `not-cisa-sbom-conformity-assessment` | Minimum elements guide federal expectations | Honesty tests on buyer copy | Same | Not a federal attestation |

## Suggested procurement sentence

“CISA’s **2026 SBOM minimum elements** refresh what federal buyers expect suppliers to **document**. ArchLucid helps you **capture and compare declared ingredients** in **sealed architecture packages**; SecureNow adds **cited Azure inventory context**. We **do not** generate application SBOMs that satisfy CISA minimum elements or certify minimum-element coverage.”