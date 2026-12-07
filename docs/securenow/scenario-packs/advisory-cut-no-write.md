> **Scope:** Fixture facilitator pack. Not customer evidence. Not an approved buyer demo.

# Scenario pack — advisory-cut-no-write

## Intent

Separate analysis recommendations from Azure execution: cut point on the path, then remediation tracker as advisory only.

## Open

- [Storyboard beat 3 — Advisory cut point](../FIXTURE_STORYBOARD.md#beat-3--advisory-cut-point)
- [Storyboard beat 4 — Engineer action](../FIXTURE_STORYBOARD.md#beat-4--engineer-action)

## Point at

Show the advisory cut point on Path inspect. Open the linked playbook or advisory remediation instance only if the fixture supplies one.

## Expected result

The cut point is a recommendation. Any proposed runbook or Terraform remains advisory, and an authorized engineer would make any Azure change outside SecureNow.

## When to stop

If the cut point is absent, record the gap and use the storyboard. If an optional playbook or instance is absent, note that it was not shown and end the walk at the cut point. Do not apply a change.

## Do not say

Do not say SecureNow changed Azure or applied Terraform.
