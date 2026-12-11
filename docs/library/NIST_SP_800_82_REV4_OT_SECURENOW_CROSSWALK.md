> **Scope:** Contributor-reference SecureNow crosswalk for NIST SP 800-82 Rev. 4 draft OT themes. Not an OT control matrix and not NIST attestation.

# NIST SP 800-82 Rev. 4 OT draft — SecureNow crosswalk (rank #40)

**Pin:** [`nist-sp-800-82-rev4-ot-draft-pin.json`](nist-sp-800-82-rev4-ot-draft-pin.json) · **Plan:** [`NIST_SP_800_82_REV4_OT_DRAFT_RESPONSE_PLAN.md`](NIST_SP_800_82_REV4_OT_DRAFT_RESPONSE_PLAN.md)

| Pin theme | NIST / buyer intent (paraphrase) | SecureNow artifact | Honest limit |
| --- | --- | --- | --- |
| `draft-ipd-not-final-baseline` | Rev. 4 remains **draft IPD** | Pin `documentStatus: draft` for procurement | Not a final Rev. 4 mapping |
| `cloud-path-to-ot-dependency` | Concern when cloud paths reach OT-related dependencies | Path rank — [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md); inspect workbench | Azure inventory snapshot — not OT VLAN discovery |
| `healthcare-industrial-medicaid-context` | Healthcare, industrial, Medicaid estates | H2 rank **#40** buyer context; architect plane — [`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md) | Customer declares OT boundaries in intake |
| `separate-from-sp-800-18-rank-18` | IT system plans ≠ OT guide | Rank **#18** plan — [`NIST_SP_800_18_REV2_RESPONSE_PLAN.md`](NIST_SP_800_18_REV2_RESPONSE_PLAN.md) | Separate honesty tests per slice |
| `findings-require-cited-path` | OT hype must not bypass path evidence | IE-15 / operational finding contracts | No alert-only OT narratives |

## Suggested procurement sentence

“NIST’s **SP 800-82 Rev. 4 initial public draft** updates **operational technology security** guidance — it is **not** a product certification and **not** final Rev. 4 yet. SecureNow ranks **may-reach cloud paths** on **your captured Azure inventory** when buyers worry about **cloud-to-OT dependency** risk in healthcare, industrial, or Medicaid contexts. We **do not** scan OT networks, **do not** certify SP 800-82, and **do not** replace your OT segmentation program. Findings still require a **cited path** on your snapshot.”