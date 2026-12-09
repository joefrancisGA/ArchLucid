using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Application.Runs.TechnologyLedger;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Contracts.Governance.Resolution;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpRunRuleProofQueryServiceTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Fact]
    public async Task TryGetAssignedRuleStatusesAsync_returns_empty_when_no_agent_keys_assigned()
    {
        Guid runKey = Guid.Parse("11111111-1111-1111-1111-111111111111");
        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.0.0",
                    ComplianceRuleKeys = ["soc2-001"],
                },
            ],
        });

        AgenticAiMcpRunRuleProofQueryService sut = CreateSut(runKey, scopeJson);

        IReadOnlyList<AgenticAiMcpRunRuleProofStatusRow>? rows =
            await sut.TryGetAssignedRuleStatusesAsync(runKey, CancellationToken.None);

        rows.Should().NotBeNull();
        rows!.Should().BeEmpty();
    }

    [Fact]
    public async Task TryGetAssignedRuleStatusesAsync_marks_manifest_rule_unproven_on_empty_manifest()
    {
        Guid runKey = Guid.Parse("22222222-2222-2222-2222-222222222222");
        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-registry-001"],
                },
            ],
        });

        Mock<IUnifiedGoldenManifestReader> manifestReader = new();
        manifestReader
            .Setup(r => r.ReadByRunIdAsync(TestScope, runKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GoldenManifest
            {
                RunId = runKey.ToString("D"),
                SystemName = "demo",
            });

        AgenticAiMcpRunRuleProofQueryService sut = CreateSut(runKey, scopeJson, manifestReader.Object);

        IReadOnlyList<AgenticAiMcpRunRuleProofStatusRow>? rows =
            await sut.TryGetAssignedRuleStatusesAsync(runKey, CancellationToken.None);

        rows.Should().ContainSingle(row =>
            row.RuleId == "agent-registry-001"
            && row.ProofStatus == "Unproven");
    }

    private static AgenticAiMcpRunRuleProofQueryService CreateSut(
        Guid runKey,
        string governanceScopeJson,
        IUnifiedGoldenManifestReader? manifestReader = null)
    {
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(TestScope);

        Mock<IRunRepository> runs = new();
        runs
            .Setup(r => r.GetByIdAsync(TestScope, runKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord
            {
                RunId = runKey,
                GovernanceScopeJson = governanceScopeJson,
            });

        Mock<IFindingsSnapshotRepository> snapshots = new();
        Mock<ITechnologyLedgerRepository> ledger = new();
        ledger
            .Setup(l => l.GetByRunIdAsync(TestScope, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IFindingEvidenceLinkageFindingEngine> linkage = new();
        linkage
            .Setup(e => e.Evaluate(It.IsAny<string>(), It.IsAny<IReadOnlyList<Contracts.Findings.Finding>>()))
            .Returns([]);

        return new AgenticAiMcpRunRuleProofQueryService(
            scopeProvider.Object,
            runs.Object,
            snapshots.Object,
            ledger.Object,
            new TechnologyConsistencyFindingEngine(),
            Options.Create(new TechnologyConsistencyFindingEngineOptions { Enabled = false }),
            linkage.Object,
            Options.Create(new FindingEvidenceLinkageFindingEngineOptions { Enabled = true }),
            operationalSecurityFindingRepository: null,
            unifiedGoldenManifestReader: manifestReader,
            azureInventorySnapshotRepository: null);
    }
}