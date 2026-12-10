> **Scope:** Contributor-reference for product and content owners. This is the response plan for the top-ranked item in the June–December 2026 publication review. It is not a policy-pack version bump, not a buyer claim, and not an SI RMF 2.0 mapping.

# SI RMF 2.0 initial public draft — response plan

**Status:** Hold. Comments are open through 8 February 2027.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 1, score 94.

**Publication:** NIST SP 2400-101.ipd, *Super Intelligence Risk Management Framework (SI RMF) 2.0, Initial Public Draft*, 9 December 2026. [PDF](https://nvlpubs.nist.gov/nistpubs/SpecialPublications/NIST.SP.2400-101.ipd.pdf). [NIST page](https://www.nist.gov/itl/si-risk-management-framework). [News](https://www.nist.gov/news-events/news/2026/12/nist-drafts-updated-super-intelligence-risk-management-framework-seeks).

## Decision

Keep the shipped Pack A mapping on **NIST AI RMF v1.0**. Do not retitle `framework` strings, do not describe the pack as an SI RMF 2.0 assessment, and do not author the unshipped NIST AI 600-1 pack against this draft.

The draft is the named successor to AI RMF 1.0. Its Core still has the four functions the pack already stores: **Govern, Map, Measure, and Manage**. NIST's reviewer note says updates to functions, categories, and subcategories are intended to stay backwards compatible with existing crosswalks and profiles. That sentence covers today's JSON, which stores the function name and not a subcategory ID. It does not cover a new claim that the pack implements Framework 2.0.

## Why this shape

The seeded rules are thematic architecture-review mappings. A sealed review cites the framework string that was true when the package was committed. Rewriting that string to a draft would make historical packages point at a text NIST can still change, and it would tell a buyer the pack had been re-validated against Framework 2.0.

Waiting in silence is also the wrong shape. The draft is public, a webinar is on 15 December 2026, and federal buyers can ask this month what the pack maps to. The hold has to be written next to the mapping, and NIST has to receive one comment from the evidence boundary the product already uses.

## Alternatives set aside

| Alternative | Why it was set aside |
| --- | --- |
| Retitle the 20 shipped rules to "SI RMF 2.0" now | The text is an initial public draft. Comments close 8 February 2027. The Playbook, Roadmap, Crosswalk, and Perspectives stay on the 1.0 texts until a final exists. |
| Map each rule to a subcategory ID from the draft | The current corpus has no subcategory IDs. A line-level diff against NIST AI 100-1 is not done. Tables in the public PDF wrap, so an ID move could be hidden in a line break. |
| Ignore the draft until the final | Buyers will ask. The comment window and the 15 December webinar are the only scheduled chances to influence the ID-stability sentence. |
| Treat Executive Order 14434 as a duty to rename ArchLucid copy | The order directs executive-branch non-statutory documents. ArchLucid is not an executive agency. Previously issued documents stay as written. New federal-facing explanation uses the draft's own name and still cites 1.0 for the shipped pack. |

## What in the draft drives the work

Confirmed from the 9 December 2026 initial public draft:

- Comment address: `SIframework@nist.gov`. Subject line: `Public Comment on SI RMF 2.0 IPD`. Deadline: 8 February 2027. NIST will publish the comments, so the message must not carry personal, customer, or tenant information.
- Public webinar: 15 December 2026, 11:30 a.m. EST. Registration is on the NIST news item.
- The introduction defines an SI system with the machine-based definition adapted from the National Artificial Intelligence Initiative Act of 2020. The 29 September 2026 executive order is the reason the new document says "super intelligence."
- Part 2 Core: GOVERN, MAP, MEASURE, MANAGE, with category numbers that still run GOVERN 1–6, MAP 1–5, MEASURE 1–4, and MANAGE 1–4.
- NIST plans to revise the Playbook, Roadmap, Crosswalk, and Perspectives after the final, not with this draft.
- The draft says Google Gemini assisted drafting and that the authors reviewed the content. Cite section and subcategory IDs. Do not treat a paraphrase of the introduction as a control statement.
- Trustworthiness characteristics in the contents run through **3.8 Accurate with Systematic Error Managed**. MEASURE 2.11 text now pairs fairness with accuracy, and MEASURE 2.12 names resource-efficiency. Confirm each of those against NIST AI 100-1 in the diff step below before calling any of them a new control.

Outcomes an architecture review must keep organizational, even after a final:

| Draft outcome | What a committed architecture package can show | What it cannot do |
| --- | --- | --- |
| GOVERN 1.1 Legal and regulatory | The design records which requirements the owner says apply | Decide applicability |
| MAP 1.5 Risk tolerances | The design points at a written tolerance | Set the organization's tolerance |
| MANAGE 1.1 Authorizing the system | The design names an authorization step | Authorize the system |
| MEASURE 2 trustworthiness evaluations | The design names a measurement hook | Produce a score that proves trustworthiness |

SecureNow path ranking does not change because of this draft. MEASURE 2.7 is an organizational security evaluation, not a path record. The publication that matches SecureNow's ranking dimensions is CISA BOD 26-04, rank 2 in the same review. That is a separate plan.

## Shipped rules that stay on 1.0

Source corpus: [`../samples/policy-packs/ai-governance-responsible-ai-rules-v1.json`](../samples/policy-packs/ai-governance-responsible-ai-rules-v1.json). Rollup: [`POLICY_PACK_APPENDIX_AI_GOVERNANCE_V1.md`](POLICY_PACK_APPENDIX_AI_GOVERNANCE_V1.md).

| Current theme | Rule keys | Draft function that still exists |
| --- | --- | --- |
| Map | `ai-gov-001`, `ai-gov-004`, `ai-gov-005`, `ai-gov-007`, `ai-gov-015`, `ai-gov-018`, `ai-gov-020` | MAP |
| Govern | `ai-gov-002`, `ai-gov-008`, `ai-gov-010`, `ai-gov-016` | GOVERN |
| Manage | `ai-gov-003`, `ai-gov-009`, `ai-gov-014`, `ai-gov-019` | MANAGE |
| Measure | `ai-gov-006`, `ai-gov-011`, `ai-gov-012`, `ai-gov-013`, `ai-gov-017` | MEASURE |

No rule key, severity, or `framework` value changes in this hold.

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1. File the hold | This change | Publish the ranking and this plan. Point the Pack A appendix and the unshipped AI pack index at the hold. Leave rule JSON and pack version alone. | Every `framework` value in the AI governance rules file still reads `NIST AI RMF v1.0`. |
| 2. Hear the webinar | 15 December 2026 | Attend or read the deck. Record whether NIST says any function or subcategory ID moved. | A dated paragraph under "Webinar record" below. If an ID moved, stop authoring and revise this hold before any other pack edit. |
| 3. Diff the IDs | By 15 January 2027 | Compare Tables 2–5 in SP 2400-101.ipd with NIST AI 100-1 (January 2023) at subcategory ID. Mark each ID same, rewritten, added, or removed. Include 3.8, MEASURE 2.11, and MEASURE 2.12. | The diff is committed into this file or a sibling linked from here. AI-07 stays unauthored. |
| 4. Send the comment | By 31 January 2027 | Send the text below from an ArchLucid address. Attach nothing from a tenant, a prompt, or a sealed package. | Mail sent with the required subject. Add the send date and the role of the sender here. Do not paste a drifted body. |
| 5. Decide after the final | After NIST publishes the final, not before | If the four function names and the backwards-compatibility statement survive, an owner review decides whether new reviews use a dual citation. A label change goes through `PolicyPackManagementService` as a version bump. | No sealed manifest is rewritten. New reviews cite the label the bump ships. |

There is no tech-backlog ID for this hold. This file is the tracking record until an owner adds one. Do not open a pack-authoring task for AI-07, AI-13, or a COSIS overlay from this draft. COSIS still has no control baseline.

## Comment to send

Send as email. Subject and address must match NIST's note so the comment is filed.

```text
To: SIframework@nist.gov
Subject: Public Comment on SI RMF 2.0 IPD

ArchLucid maintains architecture-review records for customer designs.
A record can show whether a design documents an inventory, human
oversight, third-party components, and measurement hooks. It does not
decide legal applicability, set an organization's risk tolerance,
authorize a system, or produce a trustworthiness score.

Please keep the following in the final SI RMF 2.0:

1. State that crosswalks and profiles written against AI RMF 1.0
   function and subcategory IDs remain valid citations to that
   predecessor. Publish the list of subcategory IDs that were added,
   removed, or renumbered. The reviewer note in this draft says Core
   updates are intended to be backwards compatible with mappings and
   profiles. Adopters need the ID list to rely on that sentence.

2. Keep GOVERN 1.1, MAP 1.5, and MANAGE 1.1 labeled as organizational
   outcomes. A record can show that the owner wrote the decision down.
   It cannot make the legal determination, set the tolerance, or
   authorize the system.

3. Keep MEASURE outcomes as methods and metrics that exist and are
   interpreted in context. Section 3 and MEASURE 2 should not read as
   a single score that proves a system is trustworthy.

4. Leave the Playbook, Roadmap, Crosswalk, and Perspectives on their
   AI RMF 1.0 texts until they are revised with the final. The
   definition in the introduction is still the machine-based system
   definition from the National Artificial Intelligence Initiative Act
   of 2020. Please say that documents titled AI RMF 1.0 remain the
   correct citation for work completed against that version.

We will not map shipped architecture-review rules to SI RMF 2.0 while
this text is an initial public draft.
```

## Webinar record

Not yet held. Fill this in after 15 December 2026.

| Question | Record |
| --- | --- |
| Date reviewed | |
| Any function renamed | |
| Any subcategory ID added, removed, or renumbered | |
| Effect on this hold | |

## Security, scalability, reliability, and cost

Security: the pack stays a thematic mapping. The draft is not an authorization, a legal classification, or a trustworthiness score. The comment asks NIST to keep those outcomes labeled as organizational.

Scalability: the four function names already stored on twenty rules still exist in the draft. No tenant data migration and no rule-key rewrite is required to absorb the draft.

Reliability: sealed packages keep the citation they were committed with. A later pack version applies to new reviews. Pass remains as-of the gate and pack version that produced the package.

Cost: this hold is documentation and one public email. It does not add model calls, a new evaluator, or a pack reseeding.

## Verification already done for this hold

- NIST's publication page, the 9 December 2026 news item, and SP 2400-101.ipd confirm the title, the comment address, the subject line, the 8 February 2027 deadline, and the four Core functions.
- The seeded rules file still uses `NIST AI RMF v1.0` with themes Map, Govern, Manage, and Measure only.
- Subcategory IDs were not diffed line-by-line against NIST AI 100-1. That is step 3, and it is open.

## Buyer wording while the hold is in force

Say: "Pack A is a thematic mapping to NIST AI RMF 1.0 Govern, Map, Measure, and Manage. NIST's December 2026 SI RMF 2.0 text is an initial public draft. We have not moved the pack to that draft."

Do not say: "Aligned to SI RMF 2.0," "Super Intelligence certified," or "the AI RMF mapping was updated for the executive order."
