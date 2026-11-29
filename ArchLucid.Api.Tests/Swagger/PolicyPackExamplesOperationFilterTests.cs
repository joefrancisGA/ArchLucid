using System.Reflection;
using System.Text.Json;

using ArchLucid.Api.Swagger;

using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi;

using Swashbuckle.AspNetCore.SwaggerGen;

namespace ArchLucid.Api.Tests.Swagger;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class PolicyPackExamplesOperationFilterTests
{
    [Theory]
    [InlineData(nameof(PolicyPacksControllerStub.Create), "initialContentJson")]
    [InlineData(nameof(PolicyPacksControllerStub.Publish), "contentJson")]
    [InlineData(nameof(PolicyPacksControllerStub.Assign), null)]
    public void Apply_emits_parseable_documented_request_examples(string methodName, string? embeddedContentProperty)
    {
        MethodInfo method = typeof(PolicyPacksControllerStub).GetMethod(methodName)!;
        OperationFilterContext context = new(
            new ApiDescription(), null!, new SchemaRepository(), new OpenApiDocument(), method);
        OpenApiOperation operation = new();

        new PolicyPackExamplesOperationFilter().Apply(operation, context);

        string[] description = Assert.IsType<string>(operation.Description).Split("\n```");
        Assert.Equal(3, description.Length);
        Assert.StartsWith("json\n", description[1]);
        using JsonDocument request = JsonDocument.Parse(description[1]["json\n".Length..]);
        Assert.Equal(JsonValueKind.Object, request.RootElement.ValueKind);

        if (embeddedContentProperty is null)
        {
            Assert.Equal("1.0.0", request.RootElement.GetProperty("version").GetString());
            return;
        }

        using JsonDocument content = JsonDocument.Parse(
            Assert.IsType<string>(request.RootElement.GetProperty(embeddedContentProperty).GetString()));
        Assert.Equal(JsonValueKind.Array, content.RootElement.GetProperty("complianceRuleKeys").ValueKind);
        Assert.Equal(JsonValueKind.Object, content.RootElement.GetProperty("metadata").ValueKind);
    }

    private sealed class PolicyPacksControllerStub
    {
        public void Create() { }
        public void Publish() { }
        public void Assign() { }
    }
}
