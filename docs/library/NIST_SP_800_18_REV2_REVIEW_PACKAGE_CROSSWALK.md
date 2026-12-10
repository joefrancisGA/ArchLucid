> **Scope:** Contributor-reference. Thematic crosswalk from NIST SP 800-18 Rev. 2 to ArchLucid review artifacts. Not a control-to-plan mapping and not assessor-ready SSP text.

# NIST SP 800-18 Rev. 2 — sealed review package crosswalk

**Use with:** [`NIST_SP_800_18_REV2_RESPONSE_PLAN.md`](NIST_SP_800_18_REV2_RESPONSE_PLAN.md) · **Pin:** [`nist-sp-800-18-rev2-pin.json`](nist-sp-800-18-rev2-pin.json)

| Pin theme | NIST intent (paraphrase) | ArchLucid artifact | Honest limit |
| --- | --- | --- | --- |
| `rmf-aligned-system-plan-content` | Plan describes security, privacy, supply chain for the system | Finalized **architecture package** + policy-pack findings on committed manifest | Customer ISSO owns plan narrative |
| `machine-readable-plan-artifacts` | Machine-readable plan data alongside prose | `ManifestHash`, exports, audit append-only trail — [`REVIEW_RECORD_INTEGRITY.md`](customer-facing/REVIEW_RECORD_INTEGRITY.md) | Not full OSCAL SSP |
| `sealed-package-boundary` | System owner maintains plan | Golden manifest unit of truth (TB-1003); drafts not buyer substitutes | Finalize ≠ ATO |
| `supply-chain-and-privacy-chapters` | Supply chain and privacy sections in plan | Bundled **`supply-chain-sbom`**, **`gdpr-baseline`** themes | See rank-#16 PF crosswalk when merged |
| `evidence-not-ato` | Plans inform authorization | Evidence attachment only — no assessor sign-off | No FedRAMP package claim |

## Bundled packs (manifest evidence inputs)

| Pack slug | Relevant plan chapter theme |
| --- | --- |
| `supply-chain-sbom` | Software supply chain / SBOM ingredients |
| `gdpr-baseline` | Privacy and data-protection posture questions |
| `security-architecture-baseline` | Security architecture narrative support |
| `nist-csf-2-architecture` | CSF outcome themes aligned to RMF prepare step |

## ARC-AMPE distinction

CMS ARC-AMPE Volume II **SSPP** pointers (`arc-ampe-vol2-*` sample rules) remain **advisory P2** and explicitly disclaim SSPP authoring — do not equate SSPP assistance strings with federal SP 800-18 Rev. 2 plan approval.

## Suggested procurement sentence

“Our **sealed architecture review record** gives your team a committed, hash-stable evidence package — manifest, findings, and integrity narrative — that you may **attach** while you maintain the official **NIST SP 800-18 Rev. 2** system plan in your GRC program. ArchLucid does **not** write your SSP or imply authorization to operate.”