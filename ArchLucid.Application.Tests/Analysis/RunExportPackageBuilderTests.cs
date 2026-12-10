using ArchLucid.Application.Analysis;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Assurance.Fnd149;
using ArchLucid.Application.Assurance.Fnd150;
using ArchLucid.Contracts.Architecture;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.ArtifactSynthesis.Packaging;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class RunExportPackageBuilderTests
{
    [Fact]
    public async Task BuildAsync_returns_not_found_when_run_missing()
    {
        Mock<IRunExportAuthorityMaterialLoader> materialLoader = new();
        materialLoader
            .Setup(l => l.LoadAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RunExportAuthorityMaterialLoadResult.RunNotFound());

        RunExportPackageBuilder sut = new(
            materialLoader.Object,
            Mock.Of<IArtifactQueryService>(),
            Mock.Of<IArtifactPackagingService>(),
            Mock.Of<IDeploymentConfigurationProvenanceQueryService>(),
            Mock.Of<ISecondOrderRiskAssuranceReceiptQueryService>(),
            Mock.Of<ISystemicRootCauseRemediationAdvisoryService>(),
            Mock.Of<ISystemicRootCauseRemediationPortfolioCompareService>());

        RunExportPackageResult result = await sut.BuildAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            Guid.NewGuid(),
            renderedDiagramPng: null,
            ct: CancellationToken.None);

        result.Found.Should().BeFalse();
        result.ProblemType.Should().Be("https://archlucid.example.org/errors#run-not-found");
    }

    [Fact]
    public async Task BuildAsync_passes_pre_serialized_json_and_png_without_re_serializing()
    {
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        byte[] png = [0x89, 0x50, 0x4e, 0x47];
        const string manifestJson = "{\"manifestId\":\"pre-built\"}";
        const string traceJson = "{\"trace\":\"pre-built\"}";

        Mock<IRunExportAuthorityMaterialLoader> materialLoader = new();
        materialLoader
            .Setup(l => l.LoadAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                RunExportAuthorityMaterialLoadResult.Success(
                    new RunExportAuthorityMaterial
                    {
                        ManifestId = manifestId,
                        ManifestJson = manifestJson,
                        TraceJson = traceJson,
                        ReadmeContext = new RunExportReadmeContext
                        {
                            ManifestDisplayName = "demo",
                            OperatorShellReviewRelativePath = $"/reviews/{runId:D}"
                        }
                    }));

        Mock<IArtifactQueryService> artifacts = new();
        artifacts
            .Setup(q => q.GetArtifactsByManifestIdAsync(It.IsAny<ScopeContext>(), manifestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SynthesizedArtifact>());

        Mock<IArtifactPackagingService> packaging = new();
        packaging
            .Setup(p => p.BuildRunExportPackage(
                runId,
                manifestId,
                It.IsAny<IReadOnlyList<SynthesizedArtifact>>(),
                manifestJson,
                traceJson,
                It.IsAny<RunExportReadmeContext?>(),
                png,
                null,
                null,
                null))
            .Returns(new ArtifactPackage
            {
                Content = [0x50, 0x4b],
                ContentType = "application/zip",
                PackageFileName = "export.zip"
            });

        Mock<IDeploymentConfigurationProvenanceQueryService> provenance = new();
        provenance
            .Setup(s => s.TryGetByRunIdAsync(runId.ToString("D"), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DeploymentConfigurationProvenanceResponse?)null);

        RunExportPackageBuilder sut = new(
            materialLoader.Object,
            artifacts.Object,
            packaging.Object,
            provenance.Object,
            Mock.Of<ISecondOrderRiskAssuranceReceiptQueryService>(),
            Mock.Of<ISystemicRootCauseRemediationAdvisoryService>(),
            Mock.Of<ISystemicRootCauseRemediationPortfolioCompareService>());

        RunExportPackageResult result = await sut.BuildAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            runId,
            png,
            ct: CancellationToken.None);

        result.Found.Should().BeTrue();
        result.ZipContent.Should().Equal([0x50, 0x4b]);
        packaging.VerifyAll();
    }

    [Fact]
    public async Task BuildAsync_passes_second_order_offline_export_json_when_annex_requested()
    {
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        const string releaseSha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        const string manifestJson = "{}";

        Mock<IRunExportAuthorityMaterialLoader> materialLoader = new();
        materialLoader
            .Setup(l => l.LoadAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                RunExportAuthorityMaterialLoadResult.Success(
                    new RunExportAuthorityMaterial
                    {
                        ManifestId = manifestId,
                        ManifestJson = manifestJson,
                        ReadmeContext = new RunExportReadmeContext(),
                    }));

        Mock<IArtifactQueryService> artifacts = new();
        artifacts
            .Setup(q => q.GetArtifactsByManifestIdAsync(It.IsAny<ScopeContext>(), manifestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SynthesizedArtifact>());

        SecondOrderRiskAssuranceReceiptResponse receipt = new()
        {
            RunId = runId.ToString("D"),
            Product = "ArchLucid",
        };

        Mock<ISecondOrderRiskAssuranceReceiptQueryService> secondOrder = new();
        secondOrder
            .Setup(s => s.TryBuildAsync(runId.ToString("D"), "ArchLucid", It.IsAny<SecondOrderRiskAssuranceReceiptRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(receipt);

        string expectedJson = System.Text.Encoding.UTF8.GetString(
            SecondOrderRiskArchitectureRunReceiptExportMapper.CanonicalExportBytes(
                SecondOrderRiskArchitectureRunReceiptExportMapper.Map(receipt, releaseSha)));

        Mock<IArtifactPackagingService> packaging = new();
        packaging
            .Setup(p => p.BuildRunExportPackage(
                runId,
                manifestId,
                It.IsAny<IReadOnlyList<SynthesizedArtifact>>(),
                manifestJson,
                null,
                It.IsAny<RunExportReadmeContext?>(),
                null,
                null,
                expectedJson,
                null))
            .Returns(new ArtifactPackage { Content = [0x50, 0x4b], ContentType = "application/zip", PackageFileName = "x.zip" });

        RunExportPackageBuilder sut = new(
            materialLoader.Object,
            artifacts.Object,
            packaging.Object,
            Mock.Of<IDeploymentConfigurationProvenanceQueryService>(),
            secondOrder.Object,
            Mock.Of<ISystemicRootCauseRemediationAdvisoryService>(),
            Mock.Of<ISystemicRootCauseRemediationPortfolioCompareService>());

        RunExportPackageBuildOptions options = new()
        {
            IncludeFnd147SecondOrderOfflineExport = true,
            ReleaseSha = releaseSha,
        };

        RunExportPackageResult result = await sut.BuildAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            runId,
            renderedDiagramPng: null,
            options,
            CancellationToken.None);

        result.Found.Should().BeTrue();
        packaging.VerifyAll();
    }

    [Fact]
    public async Task BuildAsync_passes_fnd149_portfolio_compare_offline_export_json_when_annex_requested()
    {
        Guid runId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        const string releaseSha = "dddddddddddddddddddddddddddddddddddddddd";
        const string manifestJson = "{}";
        string runIdText = runId.ToString("D");

        Mock<IRunExportAuthorityMaterialLoader> materialLoader = new();
        materialLoader
            .Setup(l => l.LoadAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                RunExportAuthorityMaterialLoadResult.Success(
                    new RunExportAuthorityMaterial
                    {
                        ManifestId = manifestId,
                        ManifestJson = manifestJson,
                        ReadmeContext = new RunExportReadmeContext(),
                    }));

        Mock<IArtifactQueryService> artifacts = new();
        artifacts
            .Setup(q => q.GetArtifactsByManifestIdAsync(It.IsAny<ScopeContext>(), manifestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SynthesizedArtifact>());

        SystemicRootCauseRemediationAdvisoryResponse advisory = new()
        {
            SuggestedPortfolioCompareBindings =
            [
                new SystemicRootCausePortfolioOptionActionBinding
                {
                    LayerOptionId = "resource:fix-a",
                    PortfolioActionIds = ["action-a"],
                },
            ],
        };

        Mock<ISystemicRootCauseRemediationAdvisoryService> remediationAdvisory = new();
        remediationAdvisory
            .Setup(s => s.TryGetByRunIdAsync(runIdText, It.IsAny<CancellationToken>()))
            .ReturnsAsync(advisory);

        SystemicRootCausePortfolioCompareResponse compare = new()
        {
            AdvisoryGaps = ["second_order_per_option_contingency_simulated"],
            PerOptionConcentrationContingencySimulations =
            [
                new SystemicRootCausePortfolioOptionConcentrationContingencySimulation
                {
                    OptionId = "resource:fix-a",
                    MatchedContingencyDeltas =
                    [
                        new SystemicRootCausePortfolioConcentrationContingencyDelta
                        {
                            DefiniteNewCriticalOutages = ["svc-1"],
                        },
                    ],
                },
            ],
        };

        Mock<ISystemicRootCauseRemediationPortfolioCompareService> portfolioCompare = new();
        portfolioCompare
            .Setup(s => s.TryCompareAsync(
                runIdText,
                It.Is<SystemicRootCausePortfolioCompareRequest>(r =>
                    r.IncludeRecordedConcentrationPreview && r.OptionActionBindings.Count == 1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(compare);

        string expectedJson = System.Text.Encoding.UTF8.GetString(
            SystemicRootCausePortfolioCompareExportMapper.CanonicalExportBytes(
                SystemicRootCausePortfolioCompareExportMapper.Map(runIdText, releaseSha, compare)));

        Mock<IArtifactPackagingService> packaging = new();
        packaging
            .Setup(p => p.BuildRunExportPackage(
                runId,
                manifestId,
                It.IsAny<IReadOnlyList<SynthesizedArtifact>>(),
                manifestJson,
                null,
                It.IsAny<RunExportReadmeContext?>(),
                null,
                null,
                null,
                expectedJson))
            .Returns(new ArtifactPackage { Content = [0x50, 0x4b], ContentType = "application/zip", PackageFileName = "x.zip" });

        RunExportPackageBuilder sut = new(
            materialLoader.Object,
            artifacts.Object,
            packaging.Object,
            Mock.Of<IDeploymentConfigurationProvenanceQueryService>(),
            Mock.Of<ISecondOrderRiskAssuranceReceiptQueryService>(),
            remediationAdvisory.Object,
            portfolioCompare.Object);

        RunExportPackageBuildOptions options = new()
        {
            IncludeFnd149PortfolioCompareOfflineExport = true,
            ReleaseSha = releaseSha,
        };

        RunExportPackageResult result = await sut.BuildAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            runId,
            renderedDiagramPng: null,
            options,
            CancellationToken.None);

        result.Found.Should().BeTrue();
        packaging.VerifyAll();
    }
}
