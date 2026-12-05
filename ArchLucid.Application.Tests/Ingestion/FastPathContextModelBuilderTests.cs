using ArchLucid.Application.Ingestion;
using ArchLucid.Contracts.Ingestion;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Ingestion;

[Trait("Suite", "Core")]
public sealed class FastPathContextModelBuilderTests
{
    [Fact]
    public void Build_throws_when_url_missing()
    {
        Action act = () => FastPathContextModelBuilder.Build(null);
        act.Should().Throw<ArgumentException>().WithParameterName("rawUrl");
    }

    [Fact]
    public void Build_throws_when_not_absolute_http()
    {
        Action act = () => FastPathContextModelBuilder.Build("not-a-url");
        act.Should().Throw<ArgumentException>().WithParameterName("rawUrl");
    }

    [Theory]
    [InlineData("https://example.test/team/---.git", "Target system")]
    [InlineData("https://example.test/team/___", "Target system")]
    [InlineData("https://example.test/team/_sample__app-", "Sample App")]
    public void Build_names_system_and_default_containers_even_when_slug_has_no_words(
        string repositoryUrl,
        string expectedTitle)
    {
        FastPathContextPreviewResponse result = FastPathContextModelBuilder.Build(repositoryUrl);

        result.SourceUrl.Should().Be(repositoryUrl);
        result.Elements.Should().ContainSingle(e => e.ElementId == "fast-system-1")
            .Which.Name.Should().Be(expectedTitle);
        result.Elements.Should().ContainSingle(e => e.ElementId == "fast-container-app")
            .Which.Name.Should().Be($"{expectedTitle} workload");
        result.Elements.Should().ContainSingle(e => e.ElementId == "fast-container-data")
            .Which.Name.Should().Be($"{expectedTitle} data");
    }

    [Theory]
    [InlineData("https://example.test/team/caf%C3%A9-r%C3%A9seau.git", "Café Réseau")]
    [InlineData("https://example.test/team/𐐨-sample", "𐐀 Sample")]
    [InlineData("https://example.test/team/a%2Fb%0A-sample", "A%2fb%0a Sample")]
    public void Build_names_preview_elements_with_readable_unicode_without_changing_source(
        string repositoryUrl,
        string expectedTitle)
    {
        FastPathContextPreviewResponse result = FastPathContextModelBuilder.Build(repositoryUrl);

        result.SourceUrl.Should().Be(repositoryUrl);
        result.Elements.Should().ContainSingle(e => e.ElementId == "fast-system-1")
            .Which.Name.Should().Be(expectedTitle);
        result.Elements.Should().ContainSingle(e => e.ElementId == "fast-container-app")
            .Which.Name.Should().Be($"{expectedTitle} workload");
        result.Elements.Should().ContainSingle(e => e.ElementId == "fast-container-data")
            .Which.Name.Should().Be($"{expectedTitle} data");
    }

    [Fact]
    public void Build_does_not_infer_optional_tiers_from_substrings_or_query_and_fragment_text()
    {
        FastPathContextPreviewResponse result =
            FastPathContextModelBuilder.Build("https://example.test/team/rapid-build.git?view=api#frontend");

        result.Elements.Select(static element => element.ElementId)
            .Should().Equal("fast-system-1", "fast-container-app", "fast-container-data");
    }

    [Theory]
    [InlineData("https://example.test/team/orders-ui.git")]
    [InlineData("https://example.test/team/frontend.git")]
    public void Build_keeps_explicit_web_tokens(string repositoryUrl)
    {
        FastPathContextModelBuilder.Build(repositoryUrl).Elements.Should()
            .Contain(element => element.ElementId == "fast-container-web");
    }

    [Fact]
    public void Build_returns_system_and_containers_for_github_slug()
    {
        FastPathContextPreviewResponse r =
            FastPathContextModelBuilder.Build("https://github.com/contoso/api-gateway.git");

        r.SourceUrl.Should().Be("https://github.com/contoso/api-gateway.git");
        r.Mode.Should().Be("heuristic-v1-not-from-repository");
        r.Elements.Should().Contain(e => e.Kind == "SoftwareSystem" && e.Name.Contains("Api Gateway", StringComparison.Ordinal));
        r.Elements.Should().Contain(e => e.ElementId == "fast-container-api");
    }
}
