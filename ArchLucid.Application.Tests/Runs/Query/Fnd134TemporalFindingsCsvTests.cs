using System.Text.Json;

using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Application.Reporting;
using ArchLucid.Application.Runs.Query.Stages;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;

namespace ArchLucid.Application.Tests.Runs.Query;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd134TemporalFindingsCsvTests
{
    private readonly Guid run = Guid.NewGuid();
    private readonly ScopeContext scope = new()
    {
        TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
    };

    [Theory]
    [InlineData("unknown")]
    [InlineData("incompatible")]
    [InlineData("unrecognized-future-value")]
    public void Held_snapshot_finding_is_omitted_along_with_its_otherwise_verified_duplicate(string hold)
    {
        var candidate = AgentFinding("DUPLICATE");
        var detail = Detail(candidate);
        var withheld = SnapshotFinding("duplicate", "WITHHELD_PAYLOAD");
        withheld.Properties[TemporalConclusionGate.HoldProperty] = hold;
        var ordinary = SnapshotFinding("ordinary", "ORDINARY_PAYLOAD");

        var baseline = RunFindingsCsvExportStage.PrepareTemporalBoundRows(detail, [ordinary], run, scope);
        Assert.Equal(2, baseline.FindingCount);
        Assert.Contains(candidate.Message, baseline.Render());

        var result = RunFindingsCsvExportStage.PrepareTemporalBoundRows(detail, [withheld, ordinary], run, scope);
        Assert.True(result.Omitted);
        Assert.Equal(1, result.FindingCount);
        string text = result.Render();
        Assert.StartsWith(RunFindingsCsvExportStage.TemporalHoldReviewerLine, text, StringComparison.Ordinal);
        Assert.Contains("ORDINARY_PAYLOAD", text);
        Assert.DoesNotContain("WITHHELD_PAYLOAD", text);
        Assert.DoesNotContain(candidate.Message, text);
        Assert.Empty(ArchitectureRunFindingsCsvFormatter.CollectFindingIds(result.Detail));
        Assert.Single(detail.Results![0].Findings);
        Assert.Equal(hold, withheld.Properties[TemporalConclusionGate.HoldProperty]);
    }

    [Fact]
    public void A_duplicate_snapshot_row_cannot_remove_a_hold()
    {
        var held = SnapshotFinding("same", "HELD_ROW");
        held.Properties[TemporalConclusionGate.HoldProperty] = "unknown";
        var unmarked = SnapshotFinding(" SAME ", "UNMARKED_DUPLICATE");
        var result = RunFindingsCsvExportStage.PrepareTemporalBoundRows(Detail(), [unmarked, held], run, scope);

        Assert.True(result.Omitted);
        Assert.Equal(0, result.FindingCount);
        Assert.DoesNotContain("UNMARKED_DUPLICATE", result.Render());
    }

    [Fact]
    public void Foreign_agent_snapshot_receipt_cannot_mask_a_valid_scoped_finding()
    {
        var scoped = AgentFinding("same");
        var foreignReceipt = scoped.InventoryVerification! with { ProjectId = Guid.NewGuid() };
        var foreign = SnapshotFinding("same", foreignReceipt.Claim.VerifiedStatement);
        foreign.FindingType = "AgentArchitectureFinding-Architecture";
        foreign.Rationale = foreignReceipt.Claim.VerifiedStatement;
        foreign.EnforcementTier = FindingEnforcementTier.Advisory;
        foreign.Properties[AgentInventoryFindingReceipt.PropertyKey] = JsonSerializer.Serialize(foreignReceipt);
        foreign.Properties[TemporalConclusionGate.HoldProperty] = "unknown";
        Assert.True(AuthorityFindingAuthorityGate.IsAgentResultFinding(foreign));
        Assert.Equal(foreignReceipt, AuthorityFindingAuthorityGate.ReadAgentInventoryReceipt(foreign));

        var result = RunFindingsCsvExportStage.PrepareTemporalBoundRows(Detail(scoped), [foreign], run, scope);
        Assert.False(result.Omitted);
        Assert.Equal(1, result.FindingCount);
        Assert.Contains(scoped.Message, result.Render());
    }

    [Fact]
    public void An_unmarked_snapshot_leaves_the_legacy_csv_unchanged()
    {
        var ordinary = SnapshotFinding("ordinary", "ORDINARY_PAYLOAD");
        var detail = Detail(AgentFinding("agent"));
        var authorized = RunFindingsCsvExportStage.PrepareAuthorizedFindingRows(detail, run, scope);
        string expected = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(authorized, authorityFindings: [ordinary]);

        var result = RunFindingsCsvExportStage.PrepareTemporalBoundRows(detail, [ordinary], run, scope);
        Assert.False(result.Omitted);
        Assert.Equal(2, result.FindingCount);
        Assert.Equal(expected, result.Render());
    }

    private static Finding SnapshotFinding(string id, string title) => new()
    {
        FindingId = id, Title = title, Classification = FindingClassification.DecisionGradeFinding,
    };

    private ArchitectureRunDetail Detail(params ArchitectureFinding[] findings) => new()
    {
        Results = [new AgentResult { RunId = run.ToString("D"), Findings = findings.ToList() }],
    };

    private ArchitectureFinding AgentFinding(string id)
    {
        var claim = new AgentInventoryFindingClaim(AgentInventoryClaimKind.StorageMinimumTls12, Guid.NewGuid());
        return new ArchitectureFinding
        {
            FindingId = id, Message = claim.VerifiedStatement, InventoryClaim = claim,
            EvidenceRefs = ["policy-rule:inventory-tls-verified"],
            Classification = FindingClassification.DecisionGradeFinding,
            InventoryVerification = new(AgentInventoryFindingReceipt.VerifierVersion, claim, run,
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, Guid.NewGuid(), Guid.NewGuid(),
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
        };
    }
}
