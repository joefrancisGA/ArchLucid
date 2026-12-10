> **Scope:** Contributor-response plan for H2 rank **#22** — [Guidelines on AI Act Article 50 transparency obligations](https://digital-strategy.ec.europa.eu/en/policies/guidelines-ai-transparency-obligations) (effective 2 August 2026). **ArchLucid** customer reviews and exports. Not legal advice and **not** an EU Article 50 conformity assessment.

# EU AI Act Article 50 transparency — response plan (rank #22)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`eu-ai-act-article-50-transparency-pin.json`](eu-ai-act-article-50-transparency-pin.json) · **Crosswalk:** [`EU_AI_ACT_ARTICLE_50_ARCHITECTURE_CROSSWALK.md`](EU_AI_ACT_ARTICLE_50_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#21** EU cyber action plan (when shipped) · rank **#32** voluntary transparency code · pack **AI-04** EU AI Act high-risk depth [`SPEC_AI04_EU_AI_ACT.md`](ai-pack-design-specs/SPEC_AI04_EU_AI_ACT.md).

## Decision

**Do** pin five **transparency themes** and document how **sealed review exports** interact with **deployer** labelling duties.

**Do** train GTM and solutions to separate **provider marking** (model vendors) from **deployer disclosure** (customer publications of generated text).

**Do not** claim ArchLucid **implements Article 50 marking**, **certifies EU AI Act compliance**, or **automatically labels** deepfakes in customer-facing channels.

## Do not (buyer copy)

- **Do not** imply a PDF or share link from review **is** properly labelled merely because architecture evidence is cited.
- **Do not** merge Article 50 language with high-risk Annex III conformity (separate calendar — rank **#28**).
- **Do not** promise detection of synthetic media in attachments or diagrams without customer policy.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Deployer disclosure policies | Customer legal / comms | Crosswalk + honesty tests |
| Export and share-link UX copy | Product / legal | Honest limits in help + trust center |
| AI governance pack rules | Policy engineering | Existing EU thematic strings |
| Watermarking / metadata standards | Customer / vendors | Out of scope for architecture review |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_eu_ai_act_article_50_honesty`
- `python3 scripts/ci/check_doc_links.py`