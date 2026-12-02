using ArchLucid.Application.Exports;
using ArchLucid.Decisioning.CareerArtifacts;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Exports;

[Trait("Category", "Unit")]
public sealed class ExportBundleCareerPostureResolverIsSampleRunStringScientificIntegerSnakeCaseTests
{
    [Fact]
    public void ResolveFromDeltasJson_blocks_when_is_sample_run_string_scientific_integer_one()
    {
        const string deltasJson =
            "{\"is_demo_tenant\":false,\"is_sample_run\":\"1e0\",\"structuralExecutionMode\":\"Real\",\"workingCareerRehearsalDoor\":\"career\",\"proofPackageCompleteness\":{\"runInCommittedStatus\":true}}";

        ExportBundleCareerPostureResult result = ExportBundleCareerPostureResolver.ResolveFromDeltasJson(deltasJson);

        result.IsBlocked.Should().BeTrue();
        result.BlockReason.Should().Be(CareerArtifactCompletenessValidator.SampleWorkspaceExportBlockMessage);
    }
}
