using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Api.Controllers.Admin;
using ArchLucid.Api.Tests.Billing;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;
using ArchLucid.TestSupport;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
[Collection("ArchLucidEnvMutation")]
public sealed class OperationalSafetySettingsSqlIntegrationTests
{
    private const string Path = "/v1/admin/settings/operational-safety";
    private const string ServicePath = Path + "?serviceId=graph%3Aorders";

    [SkippableFact]
    public async Task Policy_overrides_require_admin_scope_revision_and_durable_audit()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(155));
        CancellationToken ct = budget.Token;
        await using PolicyFactory factory = new();
        await factory.InitializeAsync();
        var own = new GreenfieldIntegrationTenantScope.Scope(ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);
        var sibling = own with { ProjectId = Guid.NewGuid() };
        var foreign = GreenfieldIntegrationTenantScope.CreateUniqueScope();
        foreach (var scope in new[] { own, sibling, foreign })
            await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, scope, ct);

        using HttpClient admin = CreateCaller(factory, own, ArchLucidRoles.Admin);
        using HttpClient reader = CreateCaller(factory, own, ArchLucidRoles.Reader);
        using HttpClient neighbor = CreateCaller(factory, sibling, ArchLucidRoles.Admin);
        using HttpClient otherTenant = CreateCaller(factory, foreign, ArchLucidRoles.Admin);
        using HttpResponseMessage deniedRead = await reader.GetAsync(Path, ct);
        Assert.Equal(HttpStatusCode.Forbidden, deniedRead.StatusCode);

        var zero = new OperationalSafetySettingsUpdate("none", new(MaximumCriticalOutages: 0));
        using HttpResponseMessage deniedWrite = await reader.PutAsJsonAsync(Path, zero, ct);
        Assert.Equal(HttpStatusCode.Forbidden, deniedWrite.StatusCode);
        Assert.Equal("none", (await ReadAsync(admin, Path, ct)).ExpectedRevision);

        using HttpResponseMessage saved = await admin.PutAsJsonAsync(Path, zero, ct);
        await saved.EnsureSuccessForTestAsync();
        var project = await ReadAsync(admin, Path, ct);
        Assert.NotEqual("none", project.ExpectedRevision);
        Assert.Equal(0, project.Effective.Effective.MaximumCriticalOutages);

        var serviceWrite = new OperationalSafetySettingsUpdate("none", new(MaximumCriticalOutages: 7, PreferStaffedWindow: true));
        using HttpResponseMessage service = await admin.PutAsJsonAsync(ServicePath, serviceWrite, ct);
        await service.EnsureSuccessForTestAsync();
        var view = await ReadAsync(admin, ServicePath, ct);
        Assert.Equal(7, view.Override!.MaximumCriticalOutages);
        Assert.Equal(0, view.Effective.Effective.MaximumCriticalOutages);
        Assert.True(view.Effective.Effective.PreferStaffedWindow);
        Assert.NotEqual(project.Effective.Pin, view.Effective.Pin);

        using HttpResponseMessage stale = await admin.PutAsJsonAsync(ServicePath, serviceWrite, ct);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using HttpResponseMessage malformed = await admin.PutAsJsonAsync(ServicePath,
            new { expectedRevision = view.ExpectedRevision, policy = new { allowUnreviewedExecution = true } }, ct);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal(view.Effective.Pin, (await ReadAsync(admin, ServicePath, ct)).Effective.Pin);

        foreach (HttpClient isolated in new[] { neighbor, otherTenant })
        {
            var absent = await ReadAsync(isolated, ServicePath, ct);
            Assert.Equal("none", absent.ExpectedRevision);
            Assert.Null(absent.Effective.Effective.MaximumCriticalOutages);
            Assert.NotEqual(view.Effective.Pin, absent.Effective.Pin);
        }

        using IServiceScope auditScope = factory.Services.CreateScope();
        var auditRepository = auditScope.ServiceProvider.GetRequiredService<IAuditRepository>();
        var events = await auditRepository.GetByScopeAsync(own.TenantId, own.WorkspaceId, own.ProjectId, take: 50, ct);
        Assert.Equal(2, events.Count(e => e.EventType == AuditEventTypes.OperationalSafetyPolicyUpdated));
    }

    private static async Task<OperationalSafetySettingsView> ReadAsync(HttpClient caller, string path, CancellationToken ct)
    {
        using HttpResponseMessage response = await caller.GetAsync(path, ct);
        await response.EnsureSuccessForTestAsync();
        return await response.ReadJsonForTestAsync<OperationalSafetySettingsView>(IntegrationTestBase.CreateApiJsonOptions(), ct);
    }

    private static HttpClient CreateCaller(PolicyFactory factory, GreenfieldIntegrationTenantScope.Scope scope, string role)
    {
        HttpClient client = factory.CreateClient();
        GreenfieldIntegrationTenantScope.WireScope(client, scope);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(File.ReadAllText(factory.PrivatePemPath),
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "FND120 " + role, [role], scope.TenantId, scope.WorkspaceId, scope.ProjectId, Guid.NewGuid()));
        return client;
    }

    private sealed class PolicyFactory : BillingCheckoutEndToEndSqlJwtFactoryBase
    {
        protected override IReadOnlyDictionary<string, string?> GetBillingConfiguration() =>
            new Dictionary<string, string?> { ["Hosting:Role"] = "Api" };
    }
}
