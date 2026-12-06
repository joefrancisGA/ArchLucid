using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.Host.Composition.Startup.Modules;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class FindingVerificationDocxRegistrationTests
{
    [Theory]
    [InlineData(null, typeof(OpenXmlFindingVerificationReportDocxRenderer))]
    [InlineData("OpenXml", typeof(OpenXmlFindingVerificationReportDocxRenderer))]
    [InlineData("Package", typeof(PackageFindingVerificationReportDocxRenderer))]
    public void Renderer_selection_is_explicit_and_omission_uses_the_existing_renderer(string? renderer, Type expected)
    {
        IServiceCollection services = new ServiceCollection();

        CoordinatorArtifactsCompositionModule.Register(services, Configuration(renderer));

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.IsType(expected, provider.GetRequiredService<IFindingVerificationReportDocxRenderer>());
        Assert.IsType<FindingVerificationReportExportService>(
            provider.GetRequiredService<IFindingVerificationReportExportService>());
    }

    [Fact]
    public void Unsupported_renderer_selection_is_rejected_during_registration()
    {
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() =>
            CoordinatorArtifactsCompositionModule.Register(new ServiceCollection(), Configuration("Unknown")));

        Assert.Contains("FindingVerification:DocxRenderer", error.Message, StringComparison.Ordinal);
    }

    private static IConfiguration Configuration(string? renderer) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["FindingVerification:DocxRenderer"] = renderer })
        .Build();
}
