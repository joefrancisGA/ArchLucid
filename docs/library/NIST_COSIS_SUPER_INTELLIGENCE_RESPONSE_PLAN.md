> **Scope:** Contributor-response plan for H2 rank **#34** — [NIST COSIS: SP 800-53 control overlays for super intelligence systems](https://csrc.nist.gov/projects/cosis) (project status, October 2026 rename). **Both** ArchLucid and SecureNow. Not legal advice and **not** a NIST COSIS or SP 800-53 overlay conformity assessment.

# NIST COSIS super-intelligence overlays — response plan (rank #34)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-cosis-super-intelligence-pin.json`](nist-cosis-super-intelligence-pin.json) · **Crosswalk:** [`NIST_COSIS_SUPER_INTELLIGENCE_PRODUCT_CROSSWALK.md`](NIST_COSIS_SUPER_INTELLIGENCE_PRODUCT_CROSSWALK.md)

**Related:** rank **#24** EO 14434 Super Intelligence terminology — [`EO_14434_SUPER_INTELLIGENCE_RESPONSE_PLAN.md`](EO_14434_SUPER_INTELLIGENCE_RESPONSE_PLAN.md) · rank **#1** SI RMF 2.0 IPD hold — [`SI_RMF_2_0_DRAFT_RESPONSE_PLAN.md`](SI_RMF_2_0_DRAFT_RESPONSE_PLAN.md) · Pack A — [`POLICY_PACK_APPENDIX_AI_GOVERNANCE_V1.md`](POLICY_PACK_APPENDIX_AI_GOVERNANCE_V1.md).

## Decision

**Do** explain COSIS as an **in-progress NIST overlay program** for **super intelligence systems**: as of the October 2026 project page, the **predictive-AI overlay** remained an **annotated outline**, not a mappable SP 800-53 baseline.

**Do** keep buyer copy honest: architecture evidence and path rank **do not** implement COSIS controls or prove overlay satisfaction.

**Do not** claim ArchLucid or SecureNow is **COSIS-aligned**, **SP 800-53 overlay certified**, or **authorized to assess** federal super-intelligence systems under COSIS.

## Do not (buyer copy)

- **Do not** merge COSIS overlay work with **EO 14434** executive terminology or **SI RMF 2.0** framework strings as one federal “Super Intelligence compliant” story.
- **Do not** retitle policy-pack `framework` fields to COSIS or unpublished overlay IDs.
- **Do not** imply SecureNow findings equal SP 800-53 control implementation status.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Federal ATO / overlay conversations | Customer ISSM / 3PAO | Plan + crosswalk + honesty tests |
| COSIS baseline publication | NIST | Re-pin when NIST ships overlay baseline |
| Pack framework strings | Product + assurance owner | SI RMF 2.0 hold remains canonical for framework bumps |
| Procurement answers citing COSIS | GTM | Suggested sentence in crosswalk |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_nist_cosis_super_intelligence_honesty`
- `python3 scripts/ci/check_doc_links.py`