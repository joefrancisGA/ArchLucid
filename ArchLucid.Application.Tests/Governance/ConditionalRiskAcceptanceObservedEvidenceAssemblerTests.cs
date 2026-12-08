using ArchLucid.Application.Governance;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceObservedEvidenceAssemblerTests
{
    [Fact]
    public void Expands_surface_tokens_from_inventory_graph_neighbors()
    {
        Guid resourceId = Guid.NewGuid();
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(resourceId, "primary");

        OperationalDependencyScope graphScope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot snapshot = new(
            OperationalDependencySource.AzureInventory,
            Guid.NewGuid(),
            "v1",
            null);

        OperationalDependencyGraph graph = new(
            graphScope,
            snapshot,
            [],
            [
                new OperationalDependencyEdge(
                    resourceId.ToString("D"),
                    "neighbor-a",
                    OperationalDependencyKind.Service,
                    new OperationalDependencySemantics(),
                    new OperationalDependencyEvidence(snapshot, "k1", "depends", null, null)),
            ]);

        ConditionalRiskAcceptanceConditionValidity.ObservedEvidence? evidence =
            ConditionalRiskAcceptanceObservedEvidenceAssembler.TryAssemble(graph, basis);

        evidence.Should().NotBeNull();
        evidence!.Surface.Should().Contain("primary").And.Contain("neighbor-a");
    }

    private static RiskExceptionConditionalApprovalBasis CreateBasis(Guid resourceId, string exposure) =>
        new(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            FindingId: "finding-a",
            OwnerUserId: "owner",
            ApproverUserId: "approver",
            ApprovalReceiptId: Guid.NewGuid(),
            ApprovedUtc: DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresUtc: DateTimeOffset.UtcNow.AddDays(30),
            PolicyRevision: "p1",
            PolicyLimitReference: "limit",
            BusinessJustification: "justification",
            OriginalSeverity: FindingSeverity.Warning,
            OriginalExposure: exposure,
            AssetCriticality: "high",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: new string('a', 64),
            CompensatingControlId: "control-a",
            ResourceId: resourceId);
}