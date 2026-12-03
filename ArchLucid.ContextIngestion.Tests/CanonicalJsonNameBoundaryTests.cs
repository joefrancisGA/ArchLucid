using System.Text.Json;

using ArchLucid.ContextIngestion.Infrastructure.Canonical;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CanonicalJsonNameBoundaryTests
{
    [Fact]
    public void Snake_case_lookup_accounts_for_every_uppercase_boundary()
    {
        const string name = "BatchRunIdForMainApiSetUpAfterUserKeyRollout";
        using JsonDocument document = JsonDocument.Parse(
            """{"batch_run_id_for_main_api_set_up_after_user_key_rollout":"matched"}""");
        Assert.True(CanonicalInfrastructureJsonElementReader.TryGetPropertyIgnoreCaseOrSnakeCase(
            document.RootElement, name, out JsonElement result));
        Assert.Equal("matched", result.GetString());
    }

    [Fact]
    public void Exact_spelling_takes_precedence_and_existing_acronym_separators_still_match()
    {
        using JsonDocument document = JsonDocument.Parse(
            """{"displayName":"exact","display_name":"fallback","node_i_d":"legacy"}""");
        Assert.True(CanonicalInfrastructureJsonElementReader.TryGetPropertyIgnoreCaseOrSnakeCase(
            document.RootElement, "displayName", out JsonElement exact));
        Assert.Equal("exact", exact.GetString());
        Assert.True(CanonicalInfrastructureJsonElementReader.TryGetPropertyIgnoreCaseOrSnakeCase(
            document.RootElement, "nodeID", out JsonElement acronym));
        Assert.Equal("legacy", acronym.GetString());
    }

    [Fact]
    public void Case_insensitive_preferred_spelling_beats_snake_case_alias()
    {
        using JsonDocument document = JsonDocument.Parse(
            """{"display_name":"fallback label","DISPLAYNAME":"preferred label"}""");

        Assert.True(CanonicalInfrastructureJsonElementReader.TryGetPropertyIgnoreCaseOrSnakeCase(
            document.RootElement, "displayName", out JsonElement value));
        Assert.Equal("preferred label", value.GetString());
    }
}
