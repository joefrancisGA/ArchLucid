using ArchLucid.Application.Summaries;

namespace ArchLucid.Application.Tests.Summaries;

[Trait("Category", "Unit")]
public sealed class ManifestSummaryOptionsTests
{
    [Fact]
    public void Default_options_are_independent_for_each_summary()
    {
        ManifestSummaryOptions custom = ManifestSummaryOptions.Default;
        bool initialControls = custom.IncludeRequiredControls;
        bool initialRelationships = custom.IncludeRelationships;
        int? initialMaximum = custom.MaxRelationships;
        try
        {
            custom.IncludeRequiredControls = false;
            custom.IncludeRelationships = false;
            custom.MaxRelationships = 1;

            ManifestSummaryOptions next = ManifestSummaryOptions.Default;
            Assert.NotSame(custom, next);
            Assert.True(next.IncludeRequiredControls);
            Assert.True(next.IncludeRelationships);
            Assert.Null(next.MaxRelationships);
        }
        finally
        {
            custom.IncludeRequiredControls = initialControls;
            custom.IncludeRelationships = initialRelationships;
            custom.MaxRelationships = initialMaximum;
        }
    }
}
