> **Scope:** Contributor-reference — thematic mapping from SecureNow **path kinds** to ATT&CK v20 AI techniques. **Not** automatic labels. Reviewers and pack rules may cite a technique **only when a finding cites `PathId`** and the narrative matches pinned definitions.

# MITRE ATT&CK v20 — SecureNow path technique crosswalk

**Technique pin:** [`mitre-attack-v20-ai-technique-pin.json`](mitre-attack-v20-ai-technique-pin.json)

**Rule version for path sort:** `SA09-rank-v1` — unchanged by ATT&CK v20.

| Path kind (`PathKind`) | Example secure path evidence | ATT&CK v20 technique (thematic only) | Honest limit |
| --- | --- | --- | --- |
| `Privilege` | AI workload identity with data-plane write on search or storage backing RAG | **T1608.007** AI Result Poisoning | Proves **who may change** retrieval store — not that poisoning occurred |
| `CapabilityToFlow` | Identity may reach public egress or logging from an AI-tagged resource | **T1700** AI-Enabled Exfiltration | **May reach** language only — not observed data movement |
| `IntendedReachability` | Public endpoint on AI-adjacent service in configuration | (supporting context for **T1700**) | Reachability is **intended**, not live-tested |
| `ToxicCombination` | Privilege + exposure + weak hop band on same path | (none auto-assigned) | Rank explains composition — not a specific ATT&CK technique |
| `Privilege` + `HumanAssertion` (FND-190) | Declared untrusted content can influence an agent with reach | **T1698** Indirect Prompt Injection | Requires **non-expired** human assertion — not RG inference |
| Reviewer-supplied agent UI abuse narrative | Cited path + assertion or ticket evidence | **T1699** Direct Prompt Injection | Not inferred from missing content safety flags |
| SOC assistant / autonomous defense architecture review | Pack rule cites configuration evidence | **T1685.007** Impair Autonomous Defenses | Architecture posture only — not runtime SOC bypass proof |

## Separate corpora

| Corpus | IDs | Where ArchLucid uses it |
| --- | --- | --- |
| **ATT&CK Enterprise** | `T1698`, `T1699`, `T1700`, … | This crosswalk + future finding metadata |
| **MITRE ATLAS** | `AML.T0051`, … | [`agentic-ai-mcp`](../samples/policy-packs/agentic-ai-mcp-rules-v1.json) thematic mappings; future **AI-14** pack |

Do not replace ATLAS citations with ATT&CK IDs in pack JSON without an owner-approved pack version bump.

## Related docs

- [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md) — ATT&CK v20 correspondence
- [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md) — AI workload paths
- [`MITRE_ATTACK_V20_RESPONSE_PLAN.md`](MITRE_ATTACK_V20_RESPONSE_PLAN.md)