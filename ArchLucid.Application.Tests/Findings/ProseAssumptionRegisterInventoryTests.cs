using System.IO.Compression;

using ArchLucid.Application.Findings.ProseAssumption;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class ProseAssumptionRegisterInventoryTests
{
    [Theory]
    [InlineData(CloudProvider.Aws)]
    [InlineData(CloudProvider.Gcp)]
    public async Task EmitOutcomeAsync_loads_pinned_cloud_inventory_for_register_only(CloudProvider provider)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        CloudInventoryExtractorPackageDownloadRecord package = new()
        {
            PackageId = Guid.NewGuid(),
            PackageBytes = EmptyInventoryZip(),
        };
        using CancellationTokenSource cts = new();
        CancellationToken token = cts.Token;
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope);
        Mock<ICloudInventoryExtractorPackageRepository> cloud = new(MockBehavior.Strict);
        cloud.Setup(r => r.TryGetDownloadByPackageIdAsync(scope, provider, package.PackageId, token)).ReturnsAsync(package);
        ProseAssumptionContradictionService service = new(
            scopeProvider.Object,
            new Mock<IAzureExtractorPackageRepository>(MockBehavior.Strict).Object,
            cloud.Object,
            TimeProvider.System,
            Options.Create(new RoiCostEvidenceFreshnessOptions { StaleAfterDays = 90 }));
        FindingAnalysisContext context = EffectfulFindingEngineTestSupport.CreateCloudPinnedContext(provider, package.PackageId);
        ProseAssumptionCandidate candidate = new()
        {
            Statement = "Storage must not be public.",
            DocumentPath = "review.md",
            LineNumber = 1,
            QuotedSpan = "must not be public",
            LogicalPropertyName = DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess,
            ImpliedPropertyValue = "Disabled",
        };

        ProseAssumptionContradictionOutcome outcome = await service.EmitOutcomeAsync(
            [candidate], new GraphSnapshot(), context, maxFindings: 0, maxRegisterEntries: 1, token);

        cloud.Verify(r => r.TryGetDownloadByPackageIdAsync(scope, provider, package.PackageId, token), Times.Once);
        cloud.VerifyNoOtherCalls();
        Assert.Empty(outcome.Findings);
        Assert.Single(outcome.RegisterEntries);
    }

    private static byte[] EmptyInventoryZip()
    {
        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        using (StreamWriter writer = new(archive.CreateEntry("resources.json").Open()))
            writer.Write("[]");

        return stream.ToArray();
    }
}
