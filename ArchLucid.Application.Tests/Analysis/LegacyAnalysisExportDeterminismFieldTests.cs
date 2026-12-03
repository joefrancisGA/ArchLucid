using ArchLucid.Application.Analysis;
using ArchLucid.Contracts.Metadata;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class LegacyAnalysisExportDeterminismFieldTests
{
    [Theory]
    [InlineData("DeterminismIterations")]
    [InlineData("DETERMINISMITERATIONS")]
    [InlineData("determinismIterations")]
    public void Rehydrate_treats_legacy_blank_iteration_field_as_omitted(string key)
    {
        RunExportRecord record = new()
        {
            AnalysisRequestJson = $$"""{"includeDeterminismCheck":true,"{{key}}":"   "}""",
        };
        PersistedAnalysisExportRequest request =
            Assert.IsType<PersistedAnalysisExportRequest>(AnalysisExportRequestRehydrator.Rehydrate(record));

        Assert.True(request.IncludeDeterminismCheck);
        Assert.Equal(0, request.DeterminismIterations);
    }

    [Fact]
    public void Rehydrate_preserves_real_iterations_and_rejects_nonblank_corruption()
    {
        RunExportRecord record = new()
        {
            AnalysisRequestJson = """{"includeDeterminismCheck":true,"DeterminismIterations":3}""",
        };
        PersistedAnalysisExportRequest request =
            Assert.IsType<PersistedAnalysisExportRequest>(AnalysisExportRequestRehydrator.Rehydrate(record));
        Assert.Equal(3, request.DeterminismIterations);

        record.AnalysisRequestJson = """{"includeDeterminismCheck":true,"DeterminismIterations":"invalid"}""";
        Assert.Throws<InvalidOperationException>(() => AnalysisExportRequestRehydrator.Rehydrate(record));
    }
}
