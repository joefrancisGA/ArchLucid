using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Host.Composition.ValueReports;
using ArchLucid.Persistence.Value;

using FluentAssertions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using HttpProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace ArchLucid.Api.Tests.ValueReports;

[Trait("Category", "Integration")]
public sealed class ValueReportControllerIntegrationTests : IAsyncLifetime
{
    private readonly ValueReportJwtWebAppFactory _factory = new();

    /// <summary>
    ///     One <see cref="WebApplicationFactory{TEntryPoint}" /> instance for both JWT signing keys and host extras
    ///     (avoids deriving only via <c>WithWebHostBuilder</c>, where config/DI split across two factories is easy to get
    ///     wrong in CI).
    /// </summary>
    private sealed class ValueReportJwtWebAppFactory : JwtLocalSigningWebAppFactory
    {
        protected override Dictionary<string, string?> BuildHostConfigurationOverrides()
        {
            Dictionary<string, string?> settings = base.BuildHostConfigurationOverrides();
            settings["ValueReport:Computation:AsyncJobWhenWindowDaysExceeds"] = "5000";
            settings["Demo:Enabled"] = "false";
            settings["Demo:SeedOnStartup"] = "false";
            settings["DataConsistency:InitialDelaySeconds"] = "0";
            settings["HostLeaderElection:Enabled"] = "false";

            return settings;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IValueReportMetricsReader>();
                services.AddSingleton<IValueReportMetricsReader, StubValueReportMetricsReader>();
                services.RemoveAll<IValueReportJobPollStateCache>();
                services.AddSingleton<IValueReportJobPollStateCache>(_ =>
                    new DistributedCacheValueReportJobPollStateCache(
                        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))));
            });
        }
    }

    public async Task InitializeAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ITenantRepository tenants = scope.ServiceProvider.GetRequiredService<ITenantRepository>();

        if (await tenants.GetByIdAsync(ScopeIds.DefaultTenant, CancellationToken.None) is not null)
            return;

        await tenants.InsertTenantAsync(
            ScopeIds.DefaultTenant,
            "Value report test tenant",
            "valuereporttest",
            TenantTier.Standard,
            null,
            TenantDataRegions.Default,
            CancellationToken.None);
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();

        return Task.CompletedTask;
    }

    [SkippableFact]
    public async Task Post_generate_returns_docx_when_operator_jwt_and_standard_tier()
    {
        string token = _factory.MintLocalBearerJwt("OperatorUser", [ArchLucidRoles.Operator]);

        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Uri url = new(
            "/v1/value-report/generate?from=2026-01-01T00:00:00.0000000Z&to=2026-01-10T00:00:00.0000000Z",
            UriKind.Relative);

        using HttpResponseMessage res = await client.PostAsync(url, null);

        byte[] body = await res.Content.ReadAsByteArrayAsync();

        if (res.StatusCode != HttpStatusCode.OK)
        {
            string responseBody = System.Text.Encoding.UTF8.GetString(body);
            res.StatusCode.Should().Be(HttpStatusCode.OK, "response body: {0}", responseBody);
        }

        res.Content.Headers.ContentType?.MediaType.Should()
            .Be("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        body.Should().NotBeEmpty();
    }

    [Fact]
    [Trait("Suite", "Core")]
    public async Task Get_job_docx_only_returns_a_warm_cached_report_to_its_project()
    {
        Guid siblingProject = Guid.NewGuid();
        Guid ownerJob = Guid.NewGuid();
        Guid siblingJob = Guid.NewGuid();
        const string ownerFile = "owner-value-report.docx";
        const string siblingFile = "sibling-value-report.docx";
        byte[] ownerDocument = [0x50, 0x4B, 0x03, 0x04, 0x11];
        byte[] siblingDocument = [0x50, 0x4B, 0x03, 0x04, 0x22];

        // Seed completed peer-worker entries without replacing the poll queue or authentication.
        IValueReportJobPollStateCache cache = _factory.Services.GetRequiredService<IValueReportJobPollStateCache>();
        SeedCompletedReport(cache, ownerJob, ScopeIds.DefaultProject, ownerFile, ownerDocument);
        SeedCompletedReport(cache, siblingJob, siblingProject, siblingFile, siblingDocument);

        using HttpClient client = _factory.CreateClient();

        async Task<HttpResponseMessage> PollAsync(Guid jobId, Guid projectId)
        {
            string token = JwtLocalSigningIntegrationTestTokens.MintBearerJwt(
                _factory.PrivatePemForTests,
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
                JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "ValueReportOperator",
                [ArchLucidRoles.Operator],
                ScopeIds.DefaultTenant,
                ScopeIds.DefaultWorkspace,
                projectId);
            using HttpRequestMessage request = new(HttpMethod.Get,
                new Uri($"/v1/value-report/jobs/{jobId:D}/docx", UriKind.Relative));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await client.SendAsync(request);
        }

        using HttpResponseMessage warm = await PollAsync(ownerJob, ScopeIds.DefaultProject);
        await AssertDocxAsync(warm, ownerFile, ownerDocument);
        using HttpResponseMessage siblingOwn = await PollAsync(siblingJob, siblingProject);
        await AssertDocxAsync(siblingOwn, siblingFile, siblingDocument);

        using HttpResponseMessage denied = await PollAsync(ownerJob, siblingProject);
        using HttpResponseMessage missing = await PollAsync(Guid.NewGuid(), siblingProject);

        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        Assert.Equal(missing.StatusCode, denied.StatusCode);
        Assert.Equal("application/problem+json", denied.Content.Headers.ContentType?.MediaType);
        Assert.Null(denied.Content.Headers.ContentDisposition);
        Assert.Null(denied.Headers.RetryAfter);

        HttpProblemDetails? deniedProblem = await denied.Content.ReadFromJsonAsync<HttpProblemDetails>();
        HttpProblemDetails? missingProblem = await missing.Content.ReadFromJsonAsync<HttpProblemDetails>();
        Assert.NotNull(deniedProblem);
        Assert.NotNull(missingProblem);
        Assert.Equal("Value report job was not found.", deniedProblem.Detail);
        Assert.Equal(missingProblem.Detail, deniedProblem.Detail);
        Assert.Equal(missingProblem.Type, deniedProblem.Type);

        using HttpResponseMessage ownerAgain = await PollAsync(ownerJob, ScopeIds.DefaultProject);
        await AssertDocxAsync(ownerAgain, ownerFile, ownerDocument);
    }

    private static async Task AssertDocxAsync(HttpResponseMessage response, string fileName, byte[] document)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(fileName, response.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal(document, await response.Content.ReadAsByteArrayAsync());
    }

    private static void SeedCompletedReport(
        IValueReportJobPollStateCache cache, Guid jobId, Guid projectId, string fileName, byte[] document)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new
        {
            tenantId = ScopeIds.DefaultTenant,
            workspaceId = ScopeIds.DefaultWorkspace,
            projectId,
            fromUtcInclusive = DateTimeOffset.UnixEpoch,
            toUtcExclusive = DateTimeOffset.UnixEpoch.AddDays(1),
            phase = "Completed",
            bytesBase64 = Convert.ToBase64String(document),
            fileName,
            errorMessage = (string?)null,
        });
        cache.Set($"archlucid:value-report-job:{jobId:N}", payload, new DistributedCacheEntryOptions());
    }

    private sealed class StubValueReportMetricsReader : IValueReportMetricsReader
    {
        public Task<ValueReportRawMetrics> ReadAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            DateTimeOffset fromUtcInclusive,
            DateTimeOffset toUtcExclusive,
            CancellationToken cancellationToken)
        {
            _ = tenantId;
            _ = workspaceId;
            _ = projectId;
            _ = fromUtcInclusive;
            _ = toUtcExclusive;
            _ = cancellationToken;

            ValueReportRawMetrics raw = new(
                [new ValueReportRunStatusCount("Completed", 1)],
                1,
                1,
                1,
                1,
                0,
                0,
                null,
                null,
                null,
                null,
                0,
                null,
                null,
                null);

            return Task.FromResult(raw);
        }
    }
}
