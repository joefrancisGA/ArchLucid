using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116FinalizeReadinessConflictGateTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Finalize_readiness_withholds_authoritative_seal_when_conflict_remains(bool storageCoverageOnly)
    {
        string runId = Guid.NewGuid().ToString("D");
        Guid runGuid = Guid.Parse(runId);
        Guid snapshotId = Guid.NewGuid();
        FindingsSnapshot findings = BuildConflictSnapshot(storageCoverageOnly);
        findings.FindingsSnapshotId = snapshotId;
        findings.RunId = runGuid;

        Mock<IRunRepository> runs = new();
        runs.Setup(repository => repository.GetByIdAsync(FinalizeReadinessServiceFnd116Harness.TestScope, runGuid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = runGuid,
                ArchitectureRequestId = Guid.NewGuid().ToString("D"),
                FindingsSnapshotId = snapshotId,
                StructuralExecutionMode = StructuralExecutionMode.Real,
            });

        Mock<IPreFinalizeChecklistService> checklist = new();
        checklist.Setup(service => service.BuildAsync(runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PreFinalizeChecklistResult
            {
                RunId = runId,
                ReadyToFinalize = true,
                Items = [],
            });

        FinalizeReadinessService sut = FinalizeReadinessServiceFnd116Harness.Create(
            runs.Object,
            checklist.Object,
            findings,
            transparencyTrail: new TransparencyTrail());

        FinalizeReadinessResult result = await sut.BuildAsync(runId, cancellationToken: CancellationToken.None);

        result.ReadyToFinalize.Should().BeFalse();
        result.Blocks.Should().Contain(block =>
            block.Layer == FinalizeReadinessLayers.Integrity
            && block.Code == AuthorityAnalysisCoverage.EvidenceConflictReasonCode
            && block.Message == AuthorityAnalysisCoverage.EvidenceConflictMessage);
    }

    private static FindingsSnapshot BuildConflictSnapshot(bool storageCoverageOnly)
    {
        if (storageCoverageOnly)
        {
            return new FindingsSnapshot
            {
                GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
                ResourceCoverage = new ResourceAnalysisCoverageDetail(
                    1, AnalysisCoverageStates.Incomplete, Guid.NewGuid(), new Dictionary<string, int>(), 0,
                    [new("/subscriptions/s/resourceGroups/g/providers/Microsoft.Storage/storageAccounts/a",
                        "a", "Microsoft.Storage/storageAccounts", "AllowBlobPublicAccess", "partial",
                        AuthorityAnalysisCoverage.EvidenceConflictReasonCode, null, null, null)]),
            };
        }

        return new FindingsSnapshot
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "legacy-triage",
                    FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType,
                    Severity = FindingSeverity.Critical,
                    IsMuted = true,
                    HumanReviewStatus = FindingHumanReviewStatus.Approved,
                },
            ],
        };
    }
}