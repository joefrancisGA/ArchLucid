using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ArchLucid.Api.Models.ApprovedArchitectureRegistry;
using ArchLucid.Api.Tests.Billing;
using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.TestSupport;

using Dapper;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
[Collection("ArchLucidEnvMutation")]
public sealed class ApprovedArchitectureRegistrySqlIntegrationTests
{
    private const string RegistryPath = "/v1/approved-architecture-registry";

    [SkippableFact]
    public async Task Migration_448_keeps_registry_mutations_and_historical_citations_in_exact_scope()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(135));
        CancellationToken ct = budget.Token;
        await using RegistryFactory factory = new();
        await factory.InitializeAsync();

        var own = new GreenfieldIntegrationTenantScope.Scope(ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);
        var sibling = own with { ProjectId = Guid.NewGuid() };
        var foreign = GreenfieldIntegrationTenantScope.CreateUniqueScope();

        foreach (var scope in new[] { own, sibling, foreign })
            await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, scope, ct);

        using HttpClient author = CreateCaller(factory, own);
        using HttpClient neighbor = CreateCaller(factory, sibling);
        using HttpClient otherTenant = CreateCaller(factory, foreign);
        var request = new CreateApprovedArchitectureRegistryEntryRequest
        {
            DisplayName = "Synthetic golden path",
            TechnologyName = "Synthetic technology",
            Summary = "Historical citation fixture",
        };
        author.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        using HttpResponseMessage create = await author.PostAsJsonAsync(RegistryPath, request, ct);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.ReadJsonForTestAsync<ApprovedArchitectureRegistryEntryResponse>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);
        Assert.Equal(nameof(ApprovedArchitectureRegistryEntryStatus.Approved), created.Status);
        using HttpResponseMessage createReplay = await author.PostAsJsonAsync(RegistryPath, request, ct);
        Assert.Equal(HttpStatusCode.Created, createReplay.StatusCode);
        Assert.Equal(create.Headers.Location, createReplay.Headers.Location);
        Assert.Equal("true", Assert.Single(createReplay.Headers.GetValues("X-Idempotency-Replayed")));
        Assert.Equal(created.Status, Assert.Single((await ListAsync(author, ct)).Entries, e => e.EntryId == created.EntryId).Status);
        string retirePath = RegistryPath + "/" + created.EntryId + "/retire";

        foreach (HttpClient isolated in new[] { neighbor, otherTenant })
        {
            Assert.DoesNotContain((await ListAsync(isolated, ct)).Entries, e => e.EntryId == created.EntryId);
            using HttpResponseMessage denied = await isolated.PostAsync(retirePath, content: null, ct);
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        }
        Assert.Equal(created.Status, Assert.Single((await ListAsync(author, ct)).Entries, e => e.EntryId == created.EntryId).Status);

        using HttpResponseMessage retire = await author.PostAsync(retirePath, content: null, ct);
        Assert.Equal(HttpStatusCode.OK, retire.StatusCode);
        var retained = Assert.Single((await ListAsync(author, ct)).Entries, e => e.EntryId == created.EntryId);
        Assert.Equal(nameof(ApprovedArchitectureRegistryEntryStatus.Retired), retained.Status);
        Assert.Equal(created.DisplayName, retained.DisplayName);
        Assert.Equal(created.TechnologyName, retained.TechnologyName);
        Assert.Equal(created.Summary, retained.Summary);
        using HttpResponseMessage retireReplay = await author.PostAsync(retirePath, content: null, ct);
        Assert.Equal(HttpStatusCode.OK, retireReplay.StatusCode);
        var replay = await retireReplay.ReadJsonForTestAsync<ApprovedArchitectureRegistryEntryResponse>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);
        Assert.Equal(retained.UpdatedUtc, replay.UpdatedUtc);

        using HttpResponseMessage createAfterRetire = await author.PostAsJsonAsync(RegistryPath, request, ct);
        Assert.Equal(HttpStatusCode.Created, createAfterRetire.StatusCode);
        Assert.Equal(create.Headers.Location, createAfterRetire.Headers.Location);
        Assert.Equal("true", Assert.Single(createAfterRetire.Headers.GetValues("X-Idempotency-Replayed")));
        Assert.Equal(await create.Content.ReadAsStringAsync(ct), await createAfterRetire.Content.ReadAsStringAsync(ct));
        Assert.Equal(retained.UpdatedUtc, Assert.Single((await ListAsync(author, ct)).Entries, e => e.EntryId == created.EntryId).UpdatedUtc);

        await using SqlConnection connection = new(factory.SqlConnectionString);
        string[] mutationAudits = (await connection.QueryAsync<string>(new CommandDefinition(
            """
            SELECT EventType FROM dbo.AuditEvents
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId
              AND TRY_CONVERT(uniqueidentifier, JSON_VALUE(CASE WHEN ISJSON(DataJson) = 1 THEN DataJson END, '$.entryId')) = @EntryId
            ORDER BY EventType;
            """,
            new { own.TenantId, own.WorkspaceId, own.ProjectId, EntryId = Guid.Parse(created.EntryId) },
            cancellationToken: ct))).ToArray();
        Assert.Equal(
            [AuditEventTypes.ApprovedArchitectureRegistryEntryCreated, AuditEventTypes.ApprovedArchitectureRegistryEntryRetired],
            mutationAudits);

        Finding historical = new()
        {
            Properties = { [FindingPropertyKeys.ApprovedArchitectureRegistryEntryId] = created.EntryId },
        };
        using IServiceScope services = factory.Services.CreateScope();
        var repository = services.ServiceProvider.GetRequiredService<IApprovedArchitectureRegistryRepository>();
        var resolved = ApprovedArchitectureRegistryEntryFindingResolver.Resolve(
            historical, await repository.ListAsync(ToContext(own), ct));
        Assert.NotNull(resolved);
        Assert.Equal(Guid.Parse(created.EntryId), resolved.EntryId);
        Assert.Equal(ApprovedArchitectureRegistryEntryStatus.Retired, resolved.Status);

        foreach (var isolated in new[] { sibling, foreign })
        {
            Assert.Null(ApprovedArchitectureRegistryEntryFindingResolver.Resolve(
                historical, await repository.ListAsync(ToContext(isolated), ct)));
        }
    }

    private static ScopeContext ToContext(GreenfieldIntegrationTenantScope.Scope scope) =>
        new() { TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId };

    private static async Task<ApprovedArchitectureRegistryListResponse> ListAsync(HttpClient caller, CancellationToken ct)
    {
        using HttpResponseMessage response = await caller.GetAsync(RegistryPath, ct);
        await response.EnsureSuccessForTestAsync();
        return await response.ReadJsonForTestAsync<ApprovedArchitectureRegistryListResponse>(
            IntegrationTestBase.CreateApiJsonOptions(), ct);
    }

    private static HttpClient CreateCaller(RegistryFactory factory, GreenfieldIntegrationTenantScope.Scope scope)
    {
        HttpClient client = factory.CreateClient();
        GreenfieldIntegrationTenantScope.WireScope(client, scope);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtLocalSigningIntegrationTestTokens.MintBearerJwt(File.ReadAllText(factory.PrivatePemPath),
                JwtLocalSigningWebAppFactory.JwtLocalTestIssuer, JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
                "Registry rehearsal", [ArchLucidRoles.Admin],
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, Guid.NewGuid()));
        return client;
    }

    private sealed class RegistryFactory : BillingCheckoutEndToEndSqlJwtFactoryBase
    {
        protected override IReadOnlyDictionary<string, string?> GetBillingConfiguration() =>
            new Dictionary<string, string?> { ["Hosting:Role"] = "Api" };
    }
}
