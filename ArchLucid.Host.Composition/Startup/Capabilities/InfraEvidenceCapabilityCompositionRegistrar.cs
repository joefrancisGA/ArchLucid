using ArchLucid.Application.Evidence;
using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Host.Composition.Startup.Modules;
using ArchLucid.Host.Core.Hosting;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Host.Composition.Startup;

/// <summary>Infrastructure-evidence capability composition facade.</summary>
public static partial class ServiceCollectionExtensions
{
    /// <summary>Registers infrastructure-evidence capability services.</summary>
    public static IServiceCollection AddInfraEvidenceCapability(
        this IServiceCollection services,
        IConfiguration configuration,
        ArchLucidHostingRole hostingRole)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<AzureExtractorAutoPullOptions>(
            configuration.GetSection(AzureExtractorAutoPullOptions.SectionName));
        services.Configure<SecureNowArchitectNeighborhoodOptions>(
            configuration.GetSection(SecureNowArchitectNeighborhoodOptions.SectionName));
        RegisterStructuredDiagramParsers(services);
        InfraEvidenceCompositionModule.Register(services, configuration);
        RegisterAzureExtractorAutoPullHostedService(services, hostingRole);
        RegisterAwsExtractorAutoPullHostedService(services, hostingRole);
        RegisterGcpExtractorAutoPullHostedService(services, hostingRole);
        services.Configure<EvidenceBulkUploadOptions>(
            configuration.GetSection(EvidenceBulkUploadOptions.SectionName));
        services.Configure<ZipEvidenceExpanderOptions>(
            configuration.GetSection(ZipEvidenceExpanderOptions.SectionName));
        services.AddSingleton<IZipEvidenceExpanderService, ZipEvidenceExpanderService>();
        services.AddScoped<IBulkEvidenceUploadService, BulkEvidenceUploadService>();
        services.AddScoped<IRunStoredEvidenceFileCatalogService, RunStoredEvidenceFileCatalogService>();
        services.AddScoped<IRunStoredEvidenceFileContentService, RunStoredEvidenceFileContentService>();

        return services;
    }

    private static void RegisterStructuredDiagramParsers(IServiceCollection services)
    {
        services.AddSingleton<IDiagramSourceParser, MermaidDiagramSourceParser>();
        services.AddSingleton<IDiagramSourceParser, ArchLucidDiagramJsonParser>();
        services.AddSingleton<IDiagramSourceParser, DrawIoXmlDiagramSourceParser>();
        services.AddSingleton<IDiagramSourceParser, VsdxDiagramSourceParser>();
        services.AddSingleton<IDiagramSourceParser, SvgDiagramSourceParser>();
        services.AddSingleton<StructuredDiagramParseRouter>();
        services.AddSingleton<SimulatorVisionDiagramInterpreter>();
    }
}
