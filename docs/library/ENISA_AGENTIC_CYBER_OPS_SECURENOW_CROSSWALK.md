> **Scope:** Contributor-reference — where **SecureNow** and **ArchLucid review evidence** can support ENISA’s seven-phase SOC agent roadmap. **Not** phase-gate automation. Customer SOC teams remain accountable for ENISA decision points.

# ENISA agentic cyber ops — SecureNow evidence crosswalk

**Phase pin:** [`enisa-agentic-cyber-ops-seven-phase-pin.json`](enisa-agentic-cyber-ops-seven-phase-pin.json)

**Engineering plan:** [`../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md) (FND-185–193)

**Pack seam (architecture posture, not runtime):** shipped [`agentic-ai-mcp`](../samples/policy-packs/agentic-ai-mcp-rules-v1.json)

| Phase | ENISA decision theme | SecureNow / ArchLucid evidence (honest) | Out of scope for SecureNow |
| --- | --- | --- | --- |
| **01** Research, goals & plans | Define purpose, invoker, authority, oversight | Pack A + agentic pack **review questions** on manifest; no production agent | Use-case approval workflow |
| **02** Design | Identity, permissions, tools, memory boundaries | **FND-186** identity binding; **FND-190** declared influence (HumanAssertion only); policy-pack rules citing manifest paths (**FND-191**) | Multi-agent trust boundary 2 proof without assertions |
| **03** Implementing | Least privilege, allow-lists in code/platform | **Privilege** and **capability-to-flow** paths (**FND-187**, **FND-189**); retrieval write (**FND-188**) | Tool orchestration code review; provenance in app repos |
| **04** Testing | Adversarial and failure testing before deploy | Offline prompt-injection regression (`tests/eval-datasets/prompt-injection/`) for **ArchLucid’s own** agent surfaces — not customer SOC agents | Customer purple-team, ENISA test catalogue |
| **05** Deploy | Hardened config, exposure, credential scope | **Intended reachability** + **technical exposure** on snapshot; public endpoint hops labeled **intended** not live-tested | Production rollout, emergency stop, quotas |
| **06** Operate, scale & manage | Monitor, permission creep, reassessment | **Compare snapshots** (verify on later inventory); path rank (`SA09-rank-v1`) for architect sort — see [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md) | Runtime behaviour monitoring, permission drift detection in production |
| **07** Decommission & retire | Revoke credentials, remove integrations | Document as **customer operational** procedure; inventory snapshot may show **stale** resources until next collect | Credential revocation, integration teardown proof |

## Trust boundaries (ENISA section 3)

| Boundary | SecureNow signal | Limit |
| --- | --- | --- |
| User / client → agent | Not collected from Azure RG | Prompt-injection prechecks apply to **ArchLucid** user input only |
| Agent → runtime / platform | AI workload tags (**FND-185**), PaaS packs on manifest | Not Foundry agent graph until **FND-192** |
| Agent → agent | No edge without explicit assertion | Do not infer from RG |
| Agent → external | **Capability-to-flow** paths to egress/search/logging | **May reach** wording — not observed abuse |

## Procurement answer (short)

“ArchLucid helps you **evidence Azure architecture** for AI agents that use organizational identities and cloud dependencies — the parts ENISA stresses in **design** and **deploy** gates. We do **not** operate your SOC agent, run ENISA’s testing catalogue, or sign off ENISA phase transitions.”

## Related publications (same H2 list)

- Rank **#5** MITRE ATT&CK v20 AI techniques — narrative taxonomy when paths are cited (separate PR when merged).
- Rank **#41** NCSC agentic speed — supports exposure/privilege ranking story on [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md).