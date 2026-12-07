using ArchLucid.Application.Exports;
using ArchLucid.Decisioning.CareerArtifacts;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Exports;

[Trait("Category", "Unit")]
public sealed class ExportBundleCareerPostureResolverIsSampleRunStringInfinitySnakeCaseTests
{
    [Theory]
    [InlineData("Infinity")]
    [InlineData("NaN")]
    public void ResolveFromDeltasJson_blocks_when_is_sample_run_string_is_non_finite_number(string sampleRunValue)
    {
        string deltasJson =
            "{\"is_demo_tenant\":false,\"is_sample_run\":\"" + sampleRunValue
            + "\",\"structuralExecutionMode\":\"Real\",\"workingCareerRehearsalDoor\":\"career\",\"proofPackageCompleteness\":{\"runInCommittedStatus\":true}}";

        ExportBundleCareerPostureResult result = ExportBundleCareerPostureResolver.ResolveFromDeltasJson(deltasJson);

        result.IsBlocked.Should().BeTrue();
        result.BlockReason.Should().Be(CareerArtifactCompletenessValidator.SampleWorkspaceExportBlockMessage);
    }
}