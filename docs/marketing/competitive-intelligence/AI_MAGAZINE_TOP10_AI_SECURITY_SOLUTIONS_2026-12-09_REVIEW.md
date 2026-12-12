> **Scope:** Internal review of the AI Magazine "Top 10: AI Security Solutions" ranking (9 December 2026), the follow-up research it prompted, and what both imply for SecureNow and ArchLucid. Audience: product, architecture, and go-to-market owners. Not buyer-facing copy, not an approved competitive claim sheet, and not a backlog authorization.

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# AI Magazine "Top 10: AI Security Solutions" — implications for SecureNow and ArchLucid

**Source:** [Top 10: AI Security Solutions](https://aimagazine.com/top10/top-10-ai-security-solutions) — AI Magazine, Adam Pond, 9 December 2026.

**Reviewed:** 2026-12-12. Revised the same day after follow-up research. See [Revision history](#revision-history).

**Verdict:** Neither product is ahead. Both work in a lane the listed vendors do not sell, and neither has proof yet. Microsoft, ranked third in the article, is the direct competitor for SecureNow's agent work.

**How to read this:** The article is a vendor listicle with no stated ranking method. Treat it as a market signal, not as analysis. Sections 1 to 3 paraphrase the article. Sections 4 to 8 use vendor and Microsoft public material read on 12 December 2026. None of it was tested in a lab tenant. Do not quote a claim about a named vendor without checking that vendor's current material.

---

## 1. What the article says

The ranking, from first to tenth: CrowdStrike Falcon Guardian, Palo Alto Networks Prisma AIRS, Microsoft Agent 365, Cisco AI Security, Fortinet FortiAI, SentinelOne AI Security Platform, Check Point Cyber Security Platform, Darktrace Behavioral Defense Platform, Wiz Security Platform, and HiddenLayer AISec.

| Pattern | Evidence in the article |
|---------|-------------------------|
| **Runtime enforcement dominates** | Every entry sells detection or blocking of prompt injection, data leakage, shadow AI, or agent tool misuse. Claims include a "99.9% prevention rate" (Check Point) and blocking "in less than one second" (Fortinet). |
| **Incumbents own the list** | Eight of ten are large platform vendors. Wiz now sits inside Google Cloud. HiddenLayer is the only pure-play. |
| **The agent is the unit of security** | Microsoft uses Entra Agent ID for identity boundaries. CrowdStrike discovers agents at the endpoint. Palo Alto targets memory manipulation and tool misuse. |
| **AI posture is folding into cloud security** | CrowdStrike's cloud product flags misconfigurations, excessive access, and infrastructure-as-code violations across OpenAI, Bedrock, SageMaker, and Vertex AI. |
| **No entry describes design-time review** | No entry produces an architecture review record or a later-capture verification of a fix. A listicle leaving something out does not show that nobody sells it. |

---

## 2. Implications for SecureNow

| Implication | Detail |
|-------------|--------|
| **The chosen angle is not unique** | [`SECURENOW_AI_SPM_OPPORTUNITY_REVIEW.md`](../../architecture/SECURENOW_AI_SPM_OPPORTUNITY_REVIEW.md) (8 December 2026) chose "attacks through AI": what a compromised agent's identity can reach. FND-185 to FND-193 shipped it ([`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md), [`FND193_ENGINEERING_CLOSEOUT.md`](../../assurance/FND193_ENGINEERING_CLOSEOUT.md)). The article describes that angle only as "excessive access". Outside the article, Microsoft and the non-human identity vendors sell it directly (section 6). |
| **The rejections look right** | The same review rejected runtime containment and softened the "SecureNow AI Defense" name. The article shows ten funded vendors competing on exactly that enforcement ground, with prevention claims SecureNow refuses to make. |
| **Microsoft is the closest threat** | SecureNow is Azure-only, so every SecureNow buyer is already a Microsoft customer. Agent 365 bundles Defender, Purview, and Entra on the same estate. The stated answer in [`OPENAI_ASTRA_SGS_REVIEW_2026-09-27_AND_RESPONSE.md`](../../securenow/OPENAI_ASTRA_SGS_REVIEW_2026-09-27_AND_RESPONSE.md) is that SecureNow "reconciles Defender with architecture, ownership, and remediation history". That answer has no side-by-side evidence yet. **FND-227** and **FND-232** exist to produce it. |
| **Gap: Entra Agent ID** | Before this review the repository did not mention Entra Agent ID or Agent 365 (repo-wide search, 2026-12-12). SecureNow starts AI paths from Azure AI resources and their managed identities. No code reads the `AgentServicePrincipal` or `AgentUser` principal types. Whether the collector receives them is untested. Proposed rows: **FND-229** (decision) and **FND-230** (build, only after a positive decision). |
| **Gap: agent and tool visibility** | [`FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md`](../../architecture/FND192_FOUNDRY_AGENT_MCP_VISIBILITY_DECISION.md) closed as "not visible": Reader inventory does not expose Foundry agent definitions, tools, or MCP registrations. The lab capture was never run. Competitors advertise this coverage. Proposed rows: **FND-233** (run the capture) and **FND-234** (build, only after a positive capture). |
| **Gap: keys bypass identity paths** | Anyone who can retrieve an AI account key reaches the model without an identity. SecureNow now derives list-keys control-to-data edges for `Microsoft.CognitiveServices/accounts` and `Microsoft.Search/searchServices` when `disableLocalAuth` allows (**FND-240**, closed). Event Grid, Storage, and Key Vault behavior is unchanged. |
| **Scope objections will come** | The article's vendors cover multiple clouds and employee use of SaaS AI (section 7). SecureNow covers ungoverned Azure AI resources only. Most enterprise agents are built in Microsoft 365 and Copilot Studio, not in an Azure subscription, so a Reader snapshot sees a minority of them. |
| **Snapshots age** | Agents and their tool grants change daily. SecureNow sees them at capture time. A runtime product sees them continuously. |
| **The objection table needs a row** | [`CONTROLLED_PILOT_OFFER.md`](../../securenow/CONTROLLED_PILOT_OFFER.md) answers "Why not use Defender, CSPM, or a scanner?" but has nothing for "we already bought an AI security platform". Section 8 has a draft. |

---

## 3. Implications for ArchLucid

| Implication | Detail |
|-------------|--------|
| **None of the ten is a direct competitor** | [`COMPETITIVE_LANDSCAPE.md`](../../go-to-market/COMPETITIVE_LANDSCAPE.md) names no security vendor, and that remains correct. These vendors act at runtime; ArchLucid acts before deployment. The closer competitors are AI governance platforms with intake and assessment, which [`ai_initiative_governance.md`](../../architecture/ai_initiative_governance.md) already names. |
| **The guardrail is vindicated** | [`POSITIONING.md`](../../go-to-market/POSITIONING.md) §7 says not to headline "AI-powered" or "AI governance platform". The article shows how crowded that language is, and Microsoft now uses "govern" for runtime agent control. |
| **Expect category confusion** | A buyer may say "we have Agent 365 for AI governance". The answer is that those tools enforce at runtime, while ArchLucid records who reviewed the design and what they found. |
| **Demand for pre-deployment review is plausible, not shown** | Enterprises buying these platforms are deploying agents. The shipped responsible-AI pack and the 33-rule agentic AI pack are the relevant assets ([`DEFAULT_POLICY_PACKS_V1.md`](../../go-to-market/DEFAULT_POLICY_PACKS_V1.md)). The article gives no evidence that those enterprises pay for design review. |
| **Pack content may lag buyer vocabulary** | A text search of the two shipped AI packs finds tool-registry rules and a model-registry rule. It finds no rule for a named sponsor per agent, an inventory of agents, or a bill of materials for models. A text search is not a content review. Proposed row: **FND-235** (gap table first, rule changes only where there is a gap). |
| **The platform does not meet its own pack rule** | Rule `agent-auth-002` tells customers to prefer managed identity. The platform's Content Safety guard accepts only an API key, the LLM batch transport refuses any mode except `ApiKey`, and no `azurerm_cognitive_account` under `infra/` turns key authentication off. A buyer's security reviewer can find this. Proposed rows: **FND-236** to **FND-239**. |
| **ArchLucid will be on the receiving end** | ArchLucid is itself a multi-agent Azure OpenAI product, so buyer security teams using these platforms will probe it. [`PROMPT_INJECTION_RESISTANCE_BUYER_ONE_PAGER.md`](../../go-to-market/PROMPT_INJECTION_RESISTANCE_BUYER_ONE_PAGER.md) already exists for that conversation. |

---

## 4. Is either product ahead on static review?

No. The honest statement is "different question, unproven".

| Claim | Assessment |
|-------|------------|
| "We lead on static posture" | False. Reading cloud configuration without an agent is what Wiz, CrowdStrike, Microsoft Defender, and HiddenLayer's discovery module all do. It is the commodity part. |
| "We do something they do not" | Partly true. SecureNow cites evidence for every hop and reports a gap instead of guessing. ArchLucid produces a review package with a signed manifest before deployment. Neither appears in the article. |
| "That difference matters to buyers" | Not shown. SecureNow's controlled beta is **NO_GO** and the Marketplace offer is on hold ([`MARKETPLACE_PREPUBLICATION_CONTRACT.md`](../../securenow/MARKETPLACE_PREPUBLICATION_CONTRACT.md)). The Defender benchmark (**FND-227**) has not run. The live run on the platform's own Azure AI subscription is still open ([`FND193_ENGINEERING_CLOSEOUT.md`](../../assurance/FND193_ENGINEERING_CLOSEOUT.md)). |

Do not use "ahead" in any copy until **FND-227** has an adjudicated case. `scripts/ci/check_buyer_claim_drift.py` blocks competitive **ahead** phrasing in allowlisted buyer docs (**item #6**, 2026-12-12).

---

## 5. HiddenLayer

HiddenLayer is the only pure-play on the list, so it is the nearest model for a small vendor. Facts here are from its own [platform page](https://www.hiddenlayer.com/platform) and [funding announcement](https://www.hiddenlayer.com/news/hiddenlayer-100m-series-b-ai-security). Growth figures are self-reported.

**What it sells:** four modules. Discovery of AI assets. Supply chain security, which scans model files and produces a bill of materials. Attack simulation, which is automated red teaming mapped to MITRE ATLAS. Runtime detection and response. It also sells a product that secures coding agents such as Claude Code, Cursor, and GitHub Copilot.

**Money and reach:** a $100M Series B on 2 September 2026, with Microsoft's venture fund M12 participating. Listings on the AWS, CrowdStrike, and SoftwareOne marketplaces. Integrations with Microsoft Sentinel, Splunk, GitHub Actions, JFrog, and Databricks.

| HiddenLayer practice | Should SecureNow or ArchLucid do it? |
|----------------------|--------------------------------------|
| Publishes research and attack findings | Yes, in a smaller form. Publish the **FND-227** result whichever way it comes out. |
| Sells through marketplaces buyers already use | Yes. The Azure Marketplace offer is on hold. Its buyer is Azure-only, so that is the one channel that matters. |
| Sends findings to the tools buyers already work in | Decide on one. Sentinel is the natural choice for an Azure-only buyer. No backlog row was created for it here. |
| Produces a bill of materials for models | As a pack rule only (**FND-235**). Scanning model files is a different product. |
| Secures coding agents | Review your own first (**FND-239**). Do not build a product. |
| Model scanning, red teaming, runtime detection | No. Each needs sensors or a research team. |

---

## 6. Competitors the article leaves out

**Microsoft Defender with Agent 365.** Agent 365 became generally available on 1 May 2026 ([Microsoft announcement](https://www.microsoft.com/en-us/security/blog/2026/05/01/microsoft-agent-365-now-generally-available-expands-capabilities-and-integrations/)). It costs $15 per user per month, or comes inside Microsoft 365 E7. It includes an agent registry with owners and sponsors. Defender adds a map from each agent to its identities, tool servers, and reachable cloud resources. Secondary sources describe that map as public preview. This is the same question SecureNow's agent exposure answers.

**Non-human identity vendors.** These sell an identity graph with owners and blast radius for service accounts and agents. [CB Insights](https://www.cbinsights.com/research/ai-agent-identity-acquisitions-targets/) counts nine acquisitions in this group since January 2026, including Cisco and Astrix, SailPoint and Entro, Cyera and Oasis, and Palo Alto Networks and CyberArk. Token Security remains independent. For SecureNow's agent work they are closer competitors than most of the ten in the article.

**AI governance platforms.** For ArchLucid, platforms with AI intake and assessment (Credo AI, IBM, ServiceNow) are closer than any security vendor.

---

## 7. Employee use of SaaS AI

| Figure | Source |
|--------|--------|
| 45% of employees use AI tools on corporate devices, up from 15% | 2026 Verizon DBIR, as reported by [LayerX](https://layerxsecurity.com/learn/dbir-2026-shadow-ai/) |
| 67% of that use is through personal accounts | Same |
| The average organization has 16 AI apps, 17 AI browser extensions, and 17 AI OAuth integrations | [Push Security](https://pushsecurity.com/blog/what-push-data-reveals-about-the-state-of-shadow-ai) |

Both sources are vendors that sell detection of this problem.

Seeing this use needs a sensor in the network path, on the device, or in the browser. Microsoft does it with [Entra Global Secure Access](https://learn.microsoft.com/en-us/entra/global-secure-access/concept-shadow-ai-discovery) and Purview. SecureNow reads Azure snapshots and has no such sensor.

**Position:** SecureNow does not detect employee AI use and should say so when asked. ArchLucid can ask whether a design states a policy for sanctioned AI use, which **FND-235** proposes as a pack rule. Detection is not planned.

---

## 8. Draft answer to "we already bought an AI security platform"

This is a draft for the owner. It is not approved copy and is not yet in [`CONTROLLED_PILOT_OFFER.md`](../../securenow/CONTROLLED_PILOT_OFFER.md).

> Keep it. It watches agents while they run. SecureNow answers a different question from a read-only snapshot: which identities and data each Azure AI workload may reach, with the evidence for every hop, and whether a fix closed the path at the next capture. We would run it on one subscription next to your platform and compare the first fix each one recommends. This is an evaluation, not a replacement.

The draft follows the existing discipline for the Defender row: evaluation, not a proven replacement, and side-by-side only when the buyer authorizes it.

---

## 9. Proposed backlog rows and owner actions

Eleven proposed rows are in [`AI_SECURITY_MARKET_RESPONSE_FND_PLAN.md`](../../architecture/AI_SECURITY_MARKET_RESPONSE_FND_PLAN.md) and in the active backlog. All are Medium priority with no owner assigned. None is authorized.

| Track | Rows | Proposal |
|-------|------|----------|
| Entra Agent ID and Agent 365 | **FND-229** to **FND-232** | Visibility decision, agent identities as path starting points, Agent 365 inventory decision, agent case in the Defender benchmark |
| Foundry agents, tools, MCP | **FND-233**, **FND-234** | Run the lab capture, then read project tool controls if the capture is positive |
| AI policy packs | **FND-235** | Gap table of buyer terms, then rule changes |
| Platform's own AI use | **FND-236** to **FND-239** | Entra authentication for two call paths, key authentication off, threat self-assessment, coding-agent powers review |

Recommended order for the owner. The backlog's counts table already shows 25 Critical and 402 High rows, so this list starts only what is cheap or exposed.

1. **Run the first FND-227 case.** One adjudicated comparison with Defender is the only item here that produces proof. Everything said about SecureNow's difference depends on it.
2. **Run FND-233 and FND-229 in the same lab.** Both produce a decision record and no code. The runbook and probe script for **FND-233** already exist.
3. **Start FND-236, then FND-237.** This closes the gap between the platform and its own pack rule before a buyer finds it.
4. ~~**Decide on a row for key retrieval on AI accounts.**~~ **FND-240** shipped.
5. **Approve or rewrite the draft in section 8** and add it to the pilot offer.
6. **Leave the rest parked.** **FND-230** and **FND-234** wait for their decision rows. **FND-232** waits for **FND-227**. **FND-231** needs an Agent 365 license in the lab, so wait for a positive **FND-229** before paying for one. **FND-235**, **FND-238**, and **FND-239** can wait for a free session.

Not recommended: a runtime product, model scanning, red teaming, multi-cloud coverage, detection of employee AI use, or asking customers for a new Microsoft Graph permission before **FND-229** reports.

---

## 10. Limits of this review

- The article states no ranking method and reads as vendor-supplied descriptions.
- Vendor facts in sections 5 to 7 come from vendor pages, Microsoft pages, and one analyst note, all read on 12 December 2026. Funding, growth, and survey figures are self-reported. The Defender agent map status comes from secondary sources.
- Nothing about Entra Agent ID, Agent 365, or Foundry was tested in a lab tenant. The proposed decision rows exist to do that.
- Statements about the platform's own key authentication come from reading trunk and Terraform. Production mostly consumes existing accounts, so the live setting is unknown.
- The key-retrieval gap in section 2 comes from reading one resolver. No test or snapshot confirmed it.
- The article was not added to [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](../../library/SECURITY_AI_PUBLICATIONS_2026_H2.md), because that register ranks standards and threat reports rather than media rankings.

---

## Revision history

| Date | Change |
|------|--------|
| 2026-12-12 | First version. Its verdict was that the article confirmed both products' positioning, under the heading "the wedge holds". |
| 2026-12-12 | Interim correction added Microsoft Defender and non-human identity vendors as competitors. It wrongly said Microsoft was not in the article. Microsoft Agent 365 is ranked third. |
| 2026-12-12 | Rewritten after follow-up research. New verdict. Added sections 4 to 9. Removed the wrong statement about Microsoft. Linked the proposed rows **FND-229** to **FND-239**. |
