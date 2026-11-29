using System.Collections.Concurrent;

using ArchLucid.Host.Core.Hosted;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Api.Tests;

/// <summary>Disposable API-only SQL host which leaves queued work to the test and records sanitized SQL failures.</summary>
internal sealed class LifecycleSqlApiFactory(bool queueAuthority = false) : ArchLucidApiFactory(sqlAuthorityStorage: true)
{
    private readonly SqlExceptionRecorder _sqlExceptions = new();

    protected override IReadOnlyDictionary<string, string?> GetAdditionalHostConfigurationOverrides() =>
        new Dictionary<string, string?>
        {
            ["Hosting:Role"] = "Api",
            ["HotPathCache:Enabled"] = "false",
            ["FeatureManagement:FeatureFlags:AsyncAuthorityPipeline"] = queueAuthority ? "true" : "false",
            ["FeatureManagement:AsyncAuthorityPipeline"] = queueAuthority ? "true" : "false",
        };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.Configure<MvcOptions>(options => options.Filters.Add(_sqlExceptions));
            if (!queueAuthority)
                return;

            // This test owns the timing of queued work. Exclude only the background consumer
            // from the disposable host and leave scope, persistence and HTTP guards intact.
            for (int i = services.Count - 1; i >= 0; i--)
            {
                if (services[i].ServiceType == typeof(IHostedService)
                    && services[i].ImplementationType == typeof(AuthorityPipelineWorkHostedService))
                {
                    services.RemoveAt(i);
                }
            }
        });
    }

    internal void AssertNoSqlServerFailure(HttpResponseMessage response)
    {
        if ((int)response.StatusCode >= 500 && _sqlExceptions.Failures.TryPeek(out string? failure))
            throw new InvalidOperationException($"SQL lifecycle test failed with HTTP {(int)response.StatusCode}. {failure}");
    }

    // Observe only. Leave the application's normal Problem Details/error handling untouched.
    private sealed class SqlExceptionRecorder : IExceptionFilter, IOrderedFilter
    {
        internal ConcurrentQueue<string> Failures { get; } = new();

        public int Order => int.MaxValue;

        public void OnException(ExceptionContext context)
        {
            for (Exception? ex = context.Exception; ex is not null; ex = ex.InnerException)
            {
                if (ex is SqlException sql)
                {
                    // Do not record the message, connection details, command text, or request payload.
                    Failures.Enqueue($"SQL error {sql.Number}.\n{sql.StackTrace}");
                    return;
                }
            }
        }
    }
}
