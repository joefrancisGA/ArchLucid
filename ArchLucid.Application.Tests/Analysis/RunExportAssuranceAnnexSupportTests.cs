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
            releaseSha: ValidSha,
            product: null,
            allowFnd147SecondOrderOfflineExport: true,
            out string? deadLetter);

        options.Should().BeNull();
        deadLetter.Should().BeNull();
    }

    [Fact]
    public void TryBuildWorkerPackageOptions_dead_letters_when_owner_config_disabled()
    {
        RunExportPackageBuildOptions? options = RunExportAssuranceAnnexSupport.TryBuildWorkerPackageOptions(
            includeFnd147SecondOrderOfflineExport: true,
            releaseSha: ValidSha,
            product: null,
            allowFnd147SecondOrderOfflineExport: false,
            out string? deadLetter);

        options.Should().BeNull();
        deadLetter.Should().Be(RunExportAssuranceAnnexSupport.AnnexDisabledError);
    }
}