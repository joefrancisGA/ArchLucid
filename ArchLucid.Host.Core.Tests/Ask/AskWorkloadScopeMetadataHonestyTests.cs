using ArchLucid.Host.Core.Services.Ask;

namespace ArchLucid.Host.Core.Tests.Ask;

[Trait("Category", "Unit")]
public sealed class AskWorkloadScopeMetadataHonestyTests
{
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"contextSnapshot\":null}")]
    [InlineData("{\"contextSnapshot\":{}}")]
    public void BuildPromptNote_reports_missing_scope_for_absent_or_empty_snapshot(string contextJson)
    {
        Assert.Equal(AskWorkloadScopeMetadataHonesty.ScopeMetadataAbsentNote,
            AskWorkloadScopeMetadataHonesty.BuildPromptNote(contextJson));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"contextSnapshot\":[]}")]
    [InlineData("{not-json")]
    [InlineData("{\"contextSnapshot\":{\"topologyHints\":\"worker and queue\"}}")]
    public void BuildPromptNote_does_not_claim_missing_scope_for_unknown_shape_or_present_metadata(string contextJson)
    {
        Assert.Null(AskWorkloadScopeMetadataHonesty.BuildPromptNote(contextJson));
    }
}
