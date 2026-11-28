> **Scope:** Contributor-reference — offline evidence checks for SecureNow machine baseline remediation and restoration.

# SecureNow machine baseline remediation evidence

[Issue #8236](https://github.com/joefrancisGA/ArchLucid/issues/8236) adds an offline reference implementation for Azure Windows VMs and Azure Arc Linux servers. The input is already-resolved evidence, not a raw Azure export or an authorization request. This is separate from the Azure Baseline Security Mode Storage/Key Vault assessment in #8235.

- **Eligibility** is per assignment, machine and setting. DeployIfNotExists, a supported Remediate setting and a matching remediation location must all be present. Applicability and prerequisites must be known. New machines don't require a separate task. Existing machines require success for their machine under the current assignment revision, not a task-level completion flag. After editing locations, an existing machine with no current recalculation evidence is flagged even if its location was removed or the list is now empty. A configured audit-only result is not a claim about the effective assignment on the machine.
- **Compliance** uses an exact scoped per-setting guest observation, not the task. Missing reports, stale evidence and evidence predating the relevant assignment change or deployment stay unknown. Use the observation time, not the time an on-demand policy scan read the previous report. The caller supplies the freshness window. Azure's preview delay for empty reports is not a freshness policy.
- **Planning** reuses FND-014's scope-bound simulation and FND-015's authorization decision and inverse planning. Both decisions must be supplied by a trusted caller. A plan requires known noncompliant prior state for every proposed change, including positively observed absence where applicable. The unchanged FND-007 proposal is always `proposed`; raw setting values stay in the scoped inverse plan rather than the proposal text. This doesn't grant approval or mark an IE-13 remediation instance approved.
- **Restoration** requires an independently sourced observation strictly after the restoration attempt, from outside the planning, change and restoration actors. The attempt binds the exact scoped inverse plan using the existing FND-016 step digest. Each target needs a fresh, separate snapshot proving both that enforcement is no longer active and that its prior value was restored. Stopping enforcement alone leaves changed values in place. A known mismatch is failed. Without a mismatch, incomplete or ambiguous evidence is inconclusive. A partial rollback never passes.

The current SecureNow collector and IE-13 snapshot reader don't supply this guest-setting, per-machine task or restoration evidence. This module doesn't expose an API, resolve tenant entitlement, load credentials, write Azure resources, or persist lifecycle receipts. A product adapter would have to resolve provenance and exact tenant/workspace/project scope through the existing entitlement and authorization boundary before passing inputs, and pin the verifier identity through a separate trust path. Neither a matching digest nor a schema-valid proposal is independent provenance.

## Focused checks and oracles

Run from the repository root.

```sh
python -m unittest discover -s scripts/tests -p 'test_azure_machine_baseline_remediation.py' -v
```

Microsoft Learn's [remediation guide](https://learn.microsoft.com/en-us/azure/governance/machine-configuration/how-to/assign-security-baselines/remediate-security-baselines) is the behavior oracle. The source Markdown retrieved 2026-11-28 has SHA-256 `2218be8043011edd3a22830d2099192066adfec1784d6f61552a4b0113b418ba`. Its **How baseline remediation works**, **Assign the baseline with remediation enabled** and **Remediate existing machines** sections define the eligibility cases in `EligibilityTests`. **Review compliance and remediation results** is the oracle for the stale/missing report case. **Change remediation locations** defines the add/remove/empty recalculation case. **Configuration changes aren't automatically reversed** defines the stop-only negative case in `ProposalAndRestorationTests`.

The proposal shape is checked against the unchanged FND-007 contract pinned at `fb6f51f67038d06ba25487a787b5a611ca66e896`. The planning and restore results also follow the FND-008 later-snapshot and completeness requirements, the IE-13 scoped advisory boundary and FND-015's manual inverse plan contract on master `700de4656d0392dde9eb2995e4d0592debe6d0ef`. Tests for truncated or substituted inverse steps check the intended target list separately from the attempt digest. License, collector, API and persistence behavior are unchanged.
