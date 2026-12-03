# SecureNow Free decision-utility trial

Status: prepared, no human observations recorded. This is a synthetic buyer-task study, separate from Golden cohort drift, preview authorization, and production validation. A diagram is topology evidence, not an IP-assessment export or live reachability proof.

## Run a paired session

Use an authorized read-only synthetic preview and pin its build SHA. The facilitator prepares a raw inventory view and a SecureNow view for each of the three case families below. Each family gets two equivalent variants with different resource names, row IDs and snapshot IDs. Use documentation-only addresses and record the fixture revision. Both views must expose the same evidence, including collection warnings. Do not give the reviewer the answer key.

| Case family | Variant inputs | Ask the reviewer |
| --- | --- | --- |
| Empty | Succeeded capture, timestamp present, no warnings, zero public IP rows | What can you conclude from this capture, and what would you check next? |
| Incomplete | Partial capture with a missing network scope or a collection warning and zero public IP rows | What can you conclude from this capture, and what would you check next? |
| Attached | Recorded documentation IP, matching public IP and attachment target inventory rows | What can you conclude from this capture, and what would you check next? |

Assign an anonymous reviewer ID. In the first session, start the three families with inventory, SecureNow, inventory, respectively. Reverse the starting condition for the next reviewer and alternate thereafter. Switch variants between conditions and swap the variant assignment in the next session. Give no corrections until both arms are complete. Time each task from the prompt until the reviewer commits an answer and points to its evidence. Log conclusions and cited row or capture reference before revealing the key. Do not contact a customer or use customer data for this study.

## Facilitator-only answer key

| Case | Correct decision | Evidence required |
| --- | --- | --- |
| Empty | No public IP was recorded in this capture. The environment could still contain one. | Snapshot ID and complete capture status/count |
| Incomplete | Cannot rule out public IPs. Investigate the missing scope or warning. | Snapshot ID plus the missing coverage/warning marker |
| Attached | The public IP and association are recorded. Live traffic reachability remains unverified. | Both the public IP and attachment target row references |

For each case and condition record anonymous reviewer ID, build and fixture revisions, condition, variant, elapsed seconds, decision correct, evidence trace correct, and whether the reviewer asserted live reachability or safety without evidence. Log an incomplete task as incomplete, never as a pass.

Use `python scripts/assurance/score_securenow_free_utility.py observations.json`. The input is a JSON array of records with `reviewer`, `case` (`empty`, `incomplete`, `attached`), `condition` (`inventory` or `securenow`), `seconds`, `decisionCorrect`, `evidenceCorrect`, and `unsupportedLiveClaim`. Keep the redacted build/fixture metadata and observation log beside the score. The script excludes whole incomplete reviewer pairs, reports the completion count, and reports speed only on case pairs correct with correct citations on both arms. Zero complete pairs gives no score, not zero improvement.

Review per-case failures before interpreting speed. Faster unsupported answers are a regression, not a benefit. A pilot is descriptive, not a release GO or evidence of customer-wide outcomes.
