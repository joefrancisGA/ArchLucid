using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Coordination;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RunEvidencePackagePinPreconditionTests
{
    private readonly ScopeContext _scope = new()
    {
        TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
    };

    [Fact]
    public async Task Pins_expected_receipt_and_still_rejects_later_drift()
    {
        Guid current = Guid.NewGuid();
        Mock<IAzureExtractorPackageRepository> azure = new();
        azure.Setup(r => r.TryGetLatestDownloadInScopeAsync(_scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new AzureExtractorPackageDownloadRecord { PackageId = current });
        RunEvidencePackagePinService service = NewService(azure);
        RunRecord run = new();

        await service.ApplyToRunHeaderAsync(run, _scope,
            new ArchitectureRequest { ExpectedAzureEvidencePackageId = current }, CancellationToken.None);

        Assert.Equal(current, Assert.Single(service.ResolvePinsFromHeader(run)).PackageId);
        await service.VerifyPinIntegrityOrThrowAsync(run, _scope, CancellationToken.None);

        current = Guid.NewGuid();
        await Assert.ThrowsAsync<ConflictException>(
            () => service.VerifyPinIntegrityOrThrowAsync(run, _scope, CancellationToken.None));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Rejects_unavailable_receipt_without_pinning_other_evidence(bool hasAnotherPackage)
    {
        Mock<IAzureExtractorPackageRepository> azure = new();
        azure.Setup(r => r.TryGetLatestDownloadInScopeAsync(_scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasAnotherPackage ? new AzureExtractorPackageDownloadRecord { PackageId = Guid.NewGuid() } : null);
        RunEvidencePackagePinService service = NewService(azure);
        RunRecord run = new();

        await Assert.ThrowsAsync<ConflictException>(() => service.ApplyToRunHeaderAsync(run, _scope,
            new ArchitectureRequest { ExpectedAzureEvidencePackageId = Guid.NewGuid() }, CancellationToken.None));
        Assert.False(service.HasCreateTimePinCommitment(run));
    }

    [Fact]
    public async Task Legacy_create_without_a_receipt_retains_scope_default()
    {
        Guid current = Guid.NewGuid();
        Mock<IAzureExtractorPackageRepository> azure = new();
        azure.Setup(r => r.TryGetLatestDownloadInScopeAsync(_scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureExtractorPackageDownloadRecord { PackageId = current });
        RunEvidencePackagePinService service = NewService(azure);
        RunRecord run = new();

        await service.ApplyToRunHeaderAsync(run, _scope, new ArchitectureRequest(), CancellationToken.None);
        Assert.Equal(current, Assert.Single(service.ResolvePinsFromHeader(run)).PackageId);
    }

    [Fact]
    public async Task Explicit_intake_wont_reuse_a_package_already_linked_to_a_run()
    {
        Guid current = Guid.NewGuid();
        Mock<IAzureExtractorPackageRepository> azure = new();
        azure.Setup(r => r.TryGetLatestDownloadInScopeAsync(_scope, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureExtractorPackageDownloadRecord { PackageId = current, RunId = Guid.NewGuid() });

        await Assert.ThrowsAsync<ConflictException>(() => NewService(azure).ApplyToRunHeaderAsync(
            new RunRecord(), _scope,
            new ArchitectureRequest { ExpectedAzureEvidencePackageId = current }, CancellationToken.None));
    }

    [Fact]
    public async Task Explicit_provenance_reads_the_staged_receipt_in_the_active_scope()
    {
        Guid packageId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        Mock<IAzureExtractorPackageRepository> azure = new(MockBehavior.Strict);
        azure.Setup(r => r.TryGetStagedProvenanceByPackageIdAsync(_scope, packageId, CancellationToken.None))
            .ReturnsAsync(new AzureExtractorPackageProvenance { PackageId = packageId });

        AzureExtractorPackageProvenance? resolved = await RunStarterInventoryEvidenceBundleMerger.ResolveAzureProvenanceAsync(
            new ArchitectureRequest { ExpectedAzureEvidencePackageId = packageId },
            _scope, runId, azure.Object, CancellationToken.None);

        Assert.NotNull(resolved);
        Assert.Equal(packageId, resolved.PackageId);
        azure.VerifyAll();
    }

    private static RunEvidencePackagePinService NewService(Mock<IAzureExtractorPackageRepository> azure) =>
        new(azure.Object, Mock.Of<ICloudInventoryExtractorPackageRepository>());
}
