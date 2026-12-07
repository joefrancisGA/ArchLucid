> **Scope:** Fixture facilitator pack. Not customer evidence. Not an approved buyer demo.

# Scenario pack — contributor-role-between-snapshots

## Intent

Explain deterministic two-snapshot behavior: removing a standing Contributor role assignment removes probable privilege paths in the unit fixture.

## Open

[SecureNowArchitectTwoSnapshotGoldenFixtureTests.cs](../../../ArchLucid.Application.Tests/InfraEvidence/SecureNowArchitectTwoSnapshotGoldenFixtureTests.cs)

## Point at

In `Contributor_role_assignment_removal_removes_probable_privilege_paths_between_snapshots`, compare the synthetic snapshot with the standing Contributor assignment against the snapshot without it.

## Expected result

The before snapshot produces one or more paths, all labeled **Probable**. The after snapshot produces zero. The fixture does not report any **Critical** or **High confidence** paths removed.

## When to stop

If the source or test result is unavailable, record the limitation. A **source only** review is not a test pass, and the live Compare captures screen is not a substitute for this unit fixture.

## Do not say

Do not present the unit test as a customer tenant or a sponsor demonstration.
