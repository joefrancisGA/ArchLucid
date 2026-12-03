using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Persistence.Context;

namespace ArchLucid.Persistence.Tests.Orchestration;

[Trait("Category", "Unit")]
public sealed class AuthorityPipelineWorkPayloadUnicodeTests
{
    [Theory]
    [InlineData("bundle-1", true)]
    [InlineData("bundle-1\u0300", false)]
    [InlineData("bundle-1\U0001D165", false)]
    [InlineData("bundle-\U00020000", true)]
    public void Evidence_bundle_applies_character_categories_on_both_unicode_planes(string evidenceBundleId, bool expected)
    {
        AuthorityPipelineWorkPayload payload = new()
        {
            ContextIngestionRequest = new ContextIngestionRequest(),
            EvidenceBundleId = evidenceBundleId,
        };

        Assert.Equal(expected, payload.IsValidForProcessing());
    }

    [Fact]
    public void Evidence_bundle_rejects_an_unpaired_utf16_code_unit()
    {
        AuthorityPipelineWorkPayload payload = new()
        {
            ContextIngestionRequest = new ContextIngestionRequest(),
            EvidenceBundleId = "bundle-\uD800",
        };

        Assert.False(payload.IsValidForProcessing());
    }

    [Fact]
    public void Json_round_trip_keeps_supplementary_letters_and_applies_the_same_mark_rule_as_bmp()
    {
        const string retained = "Architecture\n\U00020000";
        AuthorityPipelineWorkPayload payload = new()
        {
            ContextIngestionRequest = new ContextIngestionRequest
            {
                InlineRequirements = ["BMP mark\u0300", "Supplementary mark\U0001D165", retained],
            },
            EvidenceBundleId = "bundle-1",
        };

        AuthorityPipelineWorkPayload? result = AuthorityPipelineWorkPayloadJson.Deserialize(
            AuthorityPipelineWorkPayloadJson.Serialize(payload));

        Assert.NotNull(result);
        Assert.Equal(retained, Assert.Single(result.ContextIngestionRequest.InlineRequirements));
    }
}
