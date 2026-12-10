using ArchLucid.Application.Analysis;
using FluentAssertions;

namespace ArchLucid.Application.Tests.Analysis;

public sealed class RunExportAssuranceAnnexSupportTests
{
    private static readonly string ValidSha = new('a', 40);

    [Fact]
    public void TryBuildWorkerPackageOptions_returns_null_when_annex_not_requested()
    {
        RunExportPackageBuildOptions? options = RunExportAssuranceAnnexSupport.TryBuildWorkerPackageOptions(
            includeFnd147SecondOrderOfflineExport: false,
            includeFnd149PortfolioCompareOfflineExport: false,
            releaseSha: ValidSha,
            product: null,
            allowFnd147SecondOrderOfflineExport: true,
            allowFnd149PortfolioCompareOfflineExport: true,
            out string? deadLetter);

        options.Should().BeNull();
        deadLetter.Should().BeNull();
    }

    [Fact]
    public void TryBuildWorkerPackageOptions_dead_letters_when_fnd147_owner_config_disabled()
    {
        RunExportPackageBuildOptions? options = RunExportAssuranceAnnexSupport.TryBuildWorkerPackageOptions(
            includeFnd147SecondOrderOfflineExport: true,
            includeFnd149PortfolioCompareOfflineExport: false,
            releaseSha: ValidSha,
            product: null,
            allowFnd147SecondOrderOfflineExport: false,
            allowFnd149PortfolioCompareOfflineExport: true,
            out string? deadLetter);

        options.Should().BeNull();
        deadLetter.Should().Be(RunExportAssuranceAnnexSupport.Fnd147AnnexDisabledError);
    }

    [Fact]
    public void TryBuildWorkerPackageOptions_dead_letters_when_fnd149_owner_config_disabled()
    {
        RunExportPackageBuildOptions? options = RunExportAssuranceAnnexSupport.TryBuildWorkerPackageOptions(
            includeFnd147SecondOrderOfflineExport: false,
            includeFnd149PortfolioCompareOfflineExport: true,
            releaseSha: ValidSha,
            product: null,
            allowFnd147SecondOrderOfflineExport: true,
            allowFnd149PortfolioCompareOfflineExport: false,
            out string? deadLetter);

        options.Should().BeNull();
        deadLetter.Should().Be(RunExportAssuranceAnnexSupport.Fnd149AnnexDisabledError);
    }
}