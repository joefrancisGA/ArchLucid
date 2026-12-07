using ArchLucid.Application.Exports;
using ArchLucid.Decisioning.CareerArtifacts;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Exports;

[Trait("Category", "Unit")]
public sealed class ExportBundleCareerPostureResolverIsSampleRunStringHexSnakeCaseTests
{
    [Theory]
    [InlineData("0x1")]
    [InlineData("0X1")]
    public void ResolveFromDeltasJson_blocks_when_is_sample_run_string_is_hex_one(string sampleRunValue)
    {
        string deltasJson =
            "{\"is_demo_tenant\":false,\"is_sample_run\":\"" + sampleRunValue
            + "\",\"structuralExecutionMode\":\"Real\",\"workingCareerRehearsalDoor\":\"career\",\"proofPackageCompleteness\":{\"runInCommittedStatus\":true}}";

        ExportBundleCareerPostureResult result = ExportBundleCareerPostureResolver.ResolveFromDeltasJson(deltasJson);

        result.IsBlocked.Should().BeTrue();
        result.BlockReason.Should().Be(CareerArtifactCompletenessValidator.SampleWorkspaceExportBlockMessage);
    }
}