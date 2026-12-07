using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.HistoricalRevalidation;
using ArchLucid.Persistence.Interfaces;

using FluentAssertions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

namespace ArchLucid.Api.Tests.Operator;

/// <summary>
/// FND-110 read API proof: architecture run id pin returns projected supersession state from the store (in-memory stand-in for disposable SQL).
/// Pair with <c>SqlAssessmentCorrectionSupersessionStoreTests</c> for persistence evidence.
/// </summary>
[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class Fnd110AssessmentCorrectionPinHttpIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions ApiJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static readonly Guid OriginalAssessmentId = Guid.Parse("f0011000-0000-4000-8000-000000000010");
    private static readonly string DescriptorSha256 = new('b', 64);

    private readonly Fnd110AssessmentCorrectionWebAppFactory _factory = new();

    public async Task InitializeAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ITenantRepository tenants = scope.ServiceProvider.GetRequiredService<ITenantRepository>();

        if (await tenants.GetByIdAsync(ScopeIds.DefaultTenant, CancellationToken.None) is null)
        {
            await tenants.InsertTenantAsync(
                ScopeIds.DefaultTenant,
                "FND-110 supersession pin test tenant",
                "fnd110supersessionpin",
                TenantTier.Standard,
                null,
                TenantDataRegions.Default,
                CancellationToken.None);
        }

        ProjectScopeKey projectScope = ProjectScopeKey.Create(
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject);
        Guid corrected = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        AssessmentCorrectionSupersession row = new()
        {
            SupersessionId = Guid.Parse("cccccccc-dddd-eeee-ffff-000000000001"),
            OriginalAssessmentId = OriginalAssessmentId,
            CorrectedAssessmentId = corrected,
            OriginalDescriptorSha256 = DescriptorSha256,
            CorrectedOutputSha256 = new string('c', 64),
            ActorPrincipalId = "operator",
            InvestigationState = AssessmentCorrectionInvestigationState.ApprovedSuccessor,
            RecordedAtUtc = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero),
            SupersessionApprovalId = Guid.Parse("dddddddd-eeee-ffff-0000-111111111111"),
        };

        Mock<IArchLucidUnitOfWork> work = new(MockBehavior.Loose);

        await _factory.SeedStore.AppendAsync(projectScope, row, work.Object, CancellationToken.None);
    }

    [Fact]
    public async Task GetStatus_returns_authoritative_corrected_when_run_id_pin_matches_seeded_supersession()
    {
        using HttpClient client = _factory.CreateClient();
        string token = JwtLocalSigningIntegrationTestTokens.MintBearerJwt(
            _factory.PrivatePemForTests,
            JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
            JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
            "assessment correction reader",
            [ArchLucidRoles.Reader],
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject);

        string path =
            $"/v1/operator/assessment-corrections/{OriginalAssessmentId:D}?originalDescriptorSha256={DescriptorSha256}&coverageComplete=true";

        using HttpRequestMessage request = new(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("x-tenant-id", ScopeIds.DefaultTenant.ToString("D"));
        request.Headers.Add("x-workspace-id", ScopeIds.DefaultWorkspace.ToString("D"));
        request.Headers.Add("x-project-id", ScopeIds.DefaultProject.ToString("D"));

        using HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssessmentCorrectionStatusProjection.View? view =
            await response.Content.ReadFromJsonAsync<AssessmentCorrectionStatusProjection.View>(ApiJson);

        view.Should().NotBeNull();
        view!.OriginalAssessmentId.Should().Be(OriginalAssessmentId);
        view.State.Should().Be(AssessmentCorrectionStatusProjection.DisplayState.AuthoritativeCorrected);
        view.AuthoritativeAssessmentId.Should().NotBeNull();
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();

        return Task.CompletedTask;
    }

    private sealed class Fnd110AssessmentCorrectionWebAppFactory : JwtLocalSigningWebAppFactory
    {
        private InMemoryAssessmentCorrectionSupersessionStore? _store;

        public InMemoryAssessmentCorrectionSupersessionStore SeedStore =>
            _store ?? throw new InvalidOperationException("Store was not initialized.");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureTestServices(services =>
            {
                _store = new InMemoryAssessmentCorrectionSupersessionStore();
                services.RemoveAll<IAssessmentCorrectionSupersessionStore>();
                services.AddSingleton<IAssessmentCorrectionSupersessionStore>(_store);
                services.AddSingleton(_store);
            });
        }
    }
}