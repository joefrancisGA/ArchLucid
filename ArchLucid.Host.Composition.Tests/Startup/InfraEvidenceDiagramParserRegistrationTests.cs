using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Hosting;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InfraEvidenceDiagramParserRegistrationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evidence_parses_diagrams_and_keeps_parser_order_with_or_without_authority(bool includeAuthority)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ArchLucid:StorageProvider"] = "InMemory",
            ["AgentExecution:Mode"] = "Simulator"
        }).Build();
        ServiceCollection services = [];

        if (includeAuthority)
            services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Api);
        else
            services.AddInfraEvidenceCapability(configuration, ArchLucidHostingRole.Api);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(
            [typeof(MermaidDiagramSourceParser), typeof(ArchLucidDiagramJsonParser), typeof(DrawIoXmlDiagramSourceParser),
                typeof(VsdxDiagramSourceParser), typeof(SvgDiagramSourceParser)],
            provider.GetServices<IDiagramSourceParser>().Select(parser => parser.GetType()));
        Assert.Single(provider.GetServices<SimulatorVisionDiagramInterpreter>());
        StructuredDiagramParseRouter router = Assert.Single(provider.GetServices<StructuredDiagramParseRouter>());
        DiagramParseResult result = router.Parse(new DiagramSourceReference
        {
            Name = "fixture",
            Format = "mermaid",
            Content = """
                flowchart LR
                  api["API"]
                  sql["SQL"]
                  api --> sql
                """,
        });

        Assert.Empty(result.Warnings);
        Assert.Contains(result.Model.Edges, edge => edge.SourceId == "api" && edge.TargetId == "sql");
    }
}
