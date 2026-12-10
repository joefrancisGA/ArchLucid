using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateSnapshotSearchCoverageTests
{
    [Fact]
    public void IndicatesIncompleteLocalView_when_max_paths_cap_reached()
    {
        SecurityEvidencePathSearchCoverageRecord row = new()
        {
            SearchCoverageId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            SnapshotId = Guid.NewGuid(),
            EngineName = "privilege-path",
            LimitKind = SecurityEvidencePathSearchLimitKind.MaxPaths,
            LimitValue = 100,
            PathsEmitted = 100,
            CreatedUtc = DateTime.UtcNow,
        };

        AttackerSecurityStateSnapshotSearchCoverage.IndicatesIncompleteLocalView([row]).Should().BeTrue();
    }

    [Fact]
    public void IndicatesIncompleteLocalView_false_when_under_cap()
    {
        SecurityEvidencePathSearchCoverageRecord row = new()
        {
            SearchCoverageId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            SnapshotId = Guid.NewGuid(),
            EngineName = "privilege-path",
            LimitKind = SecurityEvidencePathSearchLimitKind.MaxPaths,
            LimitValue = 100,
            PathsEmitted = 42,
            CreatedUtc = DateTime.UtcNow,
        };

        AttackerSecurityStateSnapshotSearchCoverage.IndicatesIncompleteLocalView([row]).Should().BeFalse();
    }
}