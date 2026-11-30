using ArchLucid.ContextIngestion.Infrastructure;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InfrastructureDeclarationInputBoundaryTests
{
    [Fact]
    public void Bicep_params_take_the_active_using_and_assignments_not_commented_examples()
    {
        const string file = """
            /*
            using 'example-only.bicep'
            param sku = 'example-only'
            param unused = 'comment'
            */
            // using 'another-example.bicep'
            using 'actual.bicep' // literal block opener in a line comment: /*
            param sku = 'Production'
            param endpoint = 'https://example.test/catalog'
            """;

        Assert.True(BicepParamFileParser.TryParse(file, out string? path, out var parameters));
        Assert.Equal("actual.bicep", path);
        Assert.Equal("Production", parameters["sku"]);
        Assert.Equal("https://example.test/catalog", parameters["endpoint"]);
        Assert.False(parameters.ContainsKey("unused"));
    }

    [Fact]
    public void A_commented_using_is_not_a_bicep_param_target()
    {
        const string file = """
            // using 'sample.bicep'
            param sku = 'Example'
            """;

        Assert.False(BicepParamFileParser.TryParse(file, out string? path, out var parameters));
        Assert.Null(path);
        Assert.Empty(parameters);
    }

    [Fact]
    public async Task Malformed_cdk_sniffed_json_is_handled_like_other_unparseable_templates()
    {
        CdkSynthInfrastructureDeclarationParser parser = new(
            NullLogger<CdkSynthInfrastructureDeclarationParser>.Instance);

        IReadOnlyList<CanonicalObject> objects = await parser.ParseAsync(new InfrastructureDeclarationReference
        {
            Name = "stack-preview.json",
            Format = "cdk-synth",
            DeclarationId = "fixture-cdk",
            Content = "{ \"Resources\": ",
        }, CancellationToken.None);

        Assert.Empty(objects);
    }

    [Theory]
    [InlineData("""{"resources":[null,{"type":"compute","name":"Worker"}]}""")]
    [InlineData("""[{"type":"compute","name":"Worker","properties":null}]""")]
    public async Task Missing_slots_or_optional_properties_do_not_discard_a_valid_resource(string content)
    {
        JsonInfrastructureDeclarationParser parser = new(
            NullLogger<JsonInfrastructureDeclarationParser>.Instance);

        IReadOnlyList<CanonicalObject> objects = await parser.ParseAsync(new InfrastructureDeclarationReference
        {
            Name = "resources.json",
            Format = "json",
            DeclarationId = "fixture-resources",
            Content = content,
        }, CancellationToken.None);

        CanonicalObject worker = Assert.Single(objects);
        Assert.Equal("worker", worker.Name);
        Assert.Equal("compute", worker.Properties["resourceType"]);
        Assert.Equal("fixture-resources", worker.SourceId);
    }
}
