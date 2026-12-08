using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Data.Infrastructure;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchLucid.Host.Composition.Configuration;

internal sealed partial class SqlStorageProviderRegistrar
{
    private static void RegisterConditionalApprovalWriter(IServiceCollection services, IConfiguration configuration)
    {
        bool enforceServerCertificateTrust =
            ArchLucidConfigurationBridge.ShouldEnforceSqlServerCertificateTrust(configuration);

        string? writerConnectionString = ArchLucidConfigurationBridge.ResolveSqlConditionalApprovalWriterConnectionString(
            configuration,
            enforceServerCertificateTrust);

        if (string.IsNullOrWhiteSpace(writerConnectionString))
        {
            services.TryAddSingleton<IRiskExceptionConditionalApprovalWriter>(
                UnavailableRiskExceptionConditionalApprovalWriter.Instance);

            return;
        }

        services.TryAddSingleton<IConditionalApprovalWriterSqlConnectionFactory>(
            _ => new ConditionalApprovalWriterSqlConnectionFactory(writerConnectionString));
        services.TryAddScoped<IRiskExceptionConditionalApprovalWriter, SqlRiskExceptionConditionalApprovalWriter>();
    }
}