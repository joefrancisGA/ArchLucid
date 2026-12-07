using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Manifest;
using ArchLucid.Decisioning.DecisionTraces;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Manifest.Builders;
using ArchLucid.Decisioning.Models;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Manifest.Builders;

[Trait("Category", "Unit")]
public sealed class ConstraintsManifestSectionPopulatorTests
{
    [Fact]
    public void Populate_missing_accepted_finding_emits_warning_and_skips_constraint()
    {
        FindingsSnapshot snapshot = new()
        {
            FindingsSnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(),
            Findings =
            [
                new Finding
                {
                    FindingId = "present-id",
                    Category = "Governance",
                    EngineType = "test",
                    Severity = FindingSeverity.Critical,
                    Title = "Present constraint",
                    Rationale = "r",
                },
            ],
        };

        RuleAuditTracePayload trace = new()
        {
            AcceptedFindingIds = ["present-id", "ghost-accepted-id"],
        };

        ManifestDocument manifest = new();
        ConstraintsManifestSectionPopulator sut = new();

        sut.Populate(manifest, new FindingsSnapshotIdIndex(snapshot), trace);

        manifest.Constraints.MandatoryConstraints.Should().ContainSingle("Present constraint");
        manifest.Warnings.Should().ContainSingle(w =>
            w.Contains("Constraints", StringComparison.Ordinal)
            && w.Contains("ghost-accepted-id", StringComparison.Ordinal)
            && w.Contains("findings snapshot", StringComparison.Ordinal));
    }
}