> **Scope:** Fixture facilitator pack. Not customer evidence. Not an approved buyer demo.

# Scenario pack — later-capture-not-verified

## Intent

Demonstrate honest verification failure when a later capture or attestation element is missing.

## Open

[Storyboard beat 5 — Verify or fail honestly](../FIXTURE_STORYBOARD.md#beat-5--verify-or-fail-honestly)

## Point at

Use the deliberately incomplete later-capture example. Check for a later successful capture, a human change attestation, completed path analysis, and a substantive security postcondition.

## Expected result

When any one of the four inputs is missing, the outcome is **NOT VERIFIED**. Name the missing input instead of declaring closure.

## When to stop

If there is no incomplete fixture or the missing input cannot be identified, record what is unavailable and fall back to the storyboard. Do not switch to a passing example to demonstrate the failure case.

## Do not say

Do not say **Verified** when an element is missing; the honest label is **NOT VERIFIED**.
