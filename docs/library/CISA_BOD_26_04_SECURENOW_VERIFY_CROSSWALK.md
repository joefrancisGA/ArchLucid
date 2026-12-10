> **Scope:** Contributor-reference. Thematic crosswalk from CISA BOD 26-04 **implementation guidance** to existing SecureNow contracts. Not a control matrix and not an agency attestation.

# BOD 26-04 implementation guidance — SecureNow verify crosswalk

**Pin:** [`cisa-bod-26-04-verify-triage-pin.json`](cisa-bod-26-04-verify-triage-pin.json) · **Plan:** [`CISA_BOD_26_04_IMPLEMENTATION_RESPONSE_PLAN.md`](CISA_BOD_26_04_IMPLEMENTATION_RESPONSE_PLAN.md)

| Pin theme | CISA intent (paraphrase) | ArchLucid / SecureNow artifact | Honest limit |
| --- | --- | --- | --- |
| `forensic-triage-before-patch` | Scope and investigate before patching | Architect hypotheses + cited path inspect — [`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md) § diagnostic hypotheses; [`SECURENOW_PATH_INSPECT_WORKBENCH.md`](SECURENOW_PATH_INSPECT_WORKBENCH.md) | Topology on captured inventory — not host forensics or EDR |
| `patch-does-not-evict-intruder` | Patch ≠ evicted actor | Advisory remediation only — [`SECURENOW_ARCHITECT_HOLD.md`](SECURENOW_ARCHITECT_HOLD.md); no execute-as-cloud-mutation | No proof of attacker removal |
| `verify-on-later-snapshot` | Validate after change | Spine ends with **verify on next snapshot** — [`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md); pair compare — [`SECURENOW_ARCHITECT_METRICS.md`](SECURENOW_ARCHITECT_METRICS.md) | Requires customer to run a new capture |
| `monitoring-and-recurrence` | Keep watching | IE-15 recurrence + verification-failure metrics — [`REMEDIATION_PRIORITIZATION_AND_WAVES.md`](REMEDIATION_PRIORITIZATION_AND_WAVES.md) | Tenant finding history — not CISA continuous monitoring contract |
| `separate-from-directive-rank-2` | Four-factor patch order | IE-15 partial metadata overlap; path rank thematic exposure only — [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md) § BOD 26-04 | **Unmapped** exploit automation; no KEV fetch |

## Suggested procurement sentence

“SecureNow treats remediation as **advisory** and expects you to **re-capture inventory** to see whether dangerous paths or findings changed — the same operational idea CISA’s BOD 26-04 implementation guidance describes when it says patching alone doesn’t remove an intruder. We **do not** run federal patch order or BOD scoring.”