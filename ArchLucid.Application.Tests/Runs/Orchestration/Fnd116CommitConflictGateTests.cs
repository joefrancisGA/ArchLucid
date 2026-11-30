using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;

using Moq;

namespace ArchLucid.Application.Tests.Runs.Orchestration;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116CommitConflictGateTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Direct_commit_cannot_skip_the_conflict_hold_with_optional_quality_gate_disabled(bool storageCoverageOnly)
    {
        var optionalGate = new Mock<IFinalizeQualityGate>(MockBehavior.Strict);
        var scopeProvider = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        var sut = new CommitOutputIntegrityService(
            scopeProvider.Object,
            Mock.Of<IAgentExecutionTraceRepository>(),
            Mock.Of<IAgentOutputQualityGateOptionsResolver>(),
            Mock.Of<IRunRepository>(),
            Mock.Of<IRunStageOutcomesRepository>(),
            Mock.Of<IRunPolicyPackPinService>(),
            Mock.Of<IRunEvidencePackagePinService>(),
            Mock.Of<IArchitectureKnowledgeModelAccess>(),
            Mock.Of<IDraftRequestRepository>(),
            Mock.Of<IArchitectureVersionRepository>(),
            optionalGate.Object,
            Mock.Of<IRunAssumptionAcknowledgementService>(),
            Mock.Of<IFindingSemanticSupportBandFinalizeJudge>());

        string runId = Guid.NewGuid().ToString("N");
        var findings = new FindingsSnapshot
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            // Legacy snapshots may carry a non-security merge failure without a triage row.
            EngineFailures = storageCoverageOnly ? [] :
            [
                new FindingEngineFailure
                {
                    EngineType = "finding-merge-conflict",
                    Category = "Cost",
                    ExceptionType = "FindingMergeConflict",
                    ErrorMessage = "Competing cost evidence.",
                },
            ],
        };
        if (storageCoverageOnly)
            findings.ResourceCoverage = new ResourceAnalysisCoverageDetail(
                1, "incomplete", Guid.NewGuid(), new Dictionary<string, int>(), 0,
                [new("/subscriptions/s/resourceGroups/g/providers/Microsoft.Storage/storageAccounts/a",
                    "a", "Microsoft.Storage/storageAccounts", "AllowBlobPublicAccess", "partial",
                    AuthorityAnalysisCoverage.EvidenceConflictReasonCode, null, null, null)]);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => sut.EnsurePassOrThrowAsync(
            new ArchitectureRun { RunId = runId, StructuralExecutionMode = StructuralExecutionMode.Real },
            runId, findings, new ArchitectureRequest(), ["acknowledged"], CancellationToken.None));

        Assert.Equal(AuthorityAnalysisCoverage.EvidenceConflictMessage, exception.Message);
        optionalGate.VerifyNoOtherCalls();
        scopeProvider.VerifyNoOtherCalls();
    }
}
