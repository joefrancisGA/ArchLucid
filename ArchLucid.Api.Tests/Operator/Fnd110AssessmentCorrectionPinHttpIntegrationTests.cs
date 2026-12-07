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

    }

    [Fact]
    public async Task GetStatus_json_shape_matches_manifest_detail_consumer_contract()
    {
        Guid originalAssessmentId = Guid.Parse("f0011000-0000-4000-8000-000000000015");
        using HttpClient client = _factory.CreateClient();
        string path =
            $"/v1/operator/assessment-corrections/{originalAssessmentId:D}?originalDescriptorSha256={DescriptorSha256}&coverageComplete=true";

        using HttpResponseMessage response = await SendGetAsync(client, MintReaderToken(), path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string json = await response.Content.ReadAsStringAsync();
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        root.GetProperty("originalAssessmentId").GetGuid().Should().Be(originalAssessmentId);
        root.TryGetProperty("authoritativeAssessmentId", out _).Should().BeTrue();
        root.GetProperty("history").ValueKind.Should().Be(JsonValueKind.Array);

        AssessmentCorrectionStatusProjection.View? wireView =
            JsonSerializer.Deserialize<AssessmentCorrectionStatusProjection.View>(json, ApiJson);

        wireView!.State.Should().Be(AssessmentCorrectionStatusProjection.DisplayState.OriginalSealed);
    }

    [Fact]
    public async Task GetStatus_returns_original_sealed_when_store_has_no_supersession_for_pin()
    {
        Guid originalAssessmentId = Guid.Parse("f0011000-0000-4000-8000-000000000014");
        using HttpClient client = _factory.CreateClient();
        string path =
            $"/v1/operator/assessment-corrections/{originalAssessmentId:D}?originalDescriptorSha256={DescriptorSha256}&coverageComplete=true";

        using HttpResponseMessage response = await SendGetAsync(client, MintReaderToken(), path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssessmentCorrectionStatusProjection.View? view =
            await response.Content.ReadFromJsonAsync<AssessmentCorrectionStatusProjection.View>(ApiJson);

        view!.OriginalAssessmentId.Should().Be(originalAssessmentId);
        view.State.Should().Be(AssessmentCorrectionStatusProjection.DisplayState.OriginalSealed);
        view.AuthoritativeAssessmentId.Should().BeNull();
    }

    [Fact]
    public async Task GetStatus_returns_authoritative_corrected_when_run_id_pin_matches_seeded_supersession()
    {
        Guid originalAssessmentId = Guid.Parse("f0011000-0000-4000-8000-000000000010");
        await SeedApprovedSuccessorAsync(
            originalAssessmentId,
            supersessionId: Guid.Parse("cccccccc-dddd-eeee-ffff-000000000001"),
            correctedAssessmentId: Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            approvalId: Guid.Parse("dddddddd-eeee-ffff-0000-111111111111"),
            recordedAt: new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));

        using HttpClient client = _factory.CreateClient();
        string path =
            $"/v1/operator/assessment-corrections/{originalAssessmentId:D}?originalDescriptorSha256={DescriptorSha256}&coverageComplete=true";

        using HttpResponseMessage response = await SendGetAsync(client, MintReaderToken(), path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssessmentCorrectionStatusProjection.View? view =
            await response.Content.ReadFromJsonAsync<AssessmentCorrectionStatusProjection.View>(ApiJson);

        view.Should().NotBeNull();
        view!.OriginalAssessmentId.Should().Be(originalAssessmentId);
        view.State.Should().Be(AssessmentCorrectionStatusProjection.DisplayState.AuthoritativeCorrected);
        view.AuthoritativeAssessmentId.Should().NotBeNull();
    }

    [Fact]
    public async Task GetStatus_returns_unverified_when_coverage_complete_is_false()
    {
        Guid originalAssessmentId = Guid.Parse("f0011000-0000-4000-8000-000000000013");
        await SeedApprovedSuccessorAsync(
            originalAssessmentId,
            supersessionId: Guid.Parse("cccccccc-dddd-eeee-ffff-000000000013"),
            correctedAssessmentId: Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            approvalId: Guid.Parse("dddddddd-eeee-ffff-0000-111111111113"),
            recordedAt: new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));

        using HttpClient client = _factory.CreateClient();
        string path =
            $"/v1/operator/assessment-corrections/{originalAssessmentId:D}?originalDescriptorSha256={DescriptorSha256}&coverageComplete=false";

        using HttpResponseMessage response = await SendGetAsync(client, MintReaderToken(), path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssessmentCorrectionStatusProjection.View? view =
            await response.Content.ReadFromJsonAsync<AssessmentCorrectionStatusProjection.View>(ApiJson);

        view!.State.Should().Be(AssessmentCorrectionStatusProjection.DisplayState.Unverified);
        view.AuthoritativeAssessmentId.Should().BeNull();
    }

    [Fact]
    public async Task GetStatus_returns_unverified_when_descriptor_digest_is_invalid()
    {
        Guid originalAssessmentId = Guid.Parse("f0011000-0000-4000-8000-000000000011");
        using HttpClient client = _factory.CreateClient();
        string token = MintReaderToken();

        string path =
            $"/v1/operator/assessment-corrections/{originalAssessmentId:D}?originalDescriptorSha256=not-a-digest&coverageComplete=true";

        using HttpResponseMessage response = await SendGetAsync(client, token, path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssessmentCorrectionStatusProjection.View? view =
            await response.Content.ReadFromJsonAsync<AssessmentCorrectionStatusProjection.View>(ApiJson);

        view!.State.Should().Be(AssessmentCorrectionStatusProjection.DisplayState.Unverified);
        view.AuthoritativeAssessmentId.Should().BeNull();
    }

    [Fact]
    public async Task GetStatus_returns_ambiguous_when_two_approved_successors_exist()
    {
        Guid originalAssessmentId = Guid.Parse("f0011000-0000-4000-8000-000000000012");
        await SeedApprovedSuccessorAsync(
            originalAssessmentId,
            supersessionId: Guid.Parse("cccccccc-dddd-eeee-ffff-000000000001"),
            correctedAssessmentId: Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            approvalId: Guid.Parse("dddddddd-eeee-ffff-0000-111111111111"),
            recordedAt: new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));
        await SeedApprovedSuccessorAsync(
            originalAssessmentId,
            supersessionId: Guid.Parse("cccccccc-dddd-eeee-ffff-000000000002"),
            correctedAssessmentId: Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            approvalId: Guid.Parse("eeeeeeee-ffff-0000-1111-222222222222"),
            recordedAt: new DateTimeOffset(2026, 12, 7, 13, 0, 0, TimeSpan.Zero));

        using HttpClient client = _factory.CreateClient();
        string path =
            $"/v1/operator/assessment-corrections/{originalAssessmentId:D}?originalDescriptorSha256={DescriptorSha256}&coverageComplete=true";

        using HttpResponseMessage response = await SendGetAsync(client, MintReaderToken(), path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AssessmentCorrectionStatusProjection.View? view =
            await response.Content.ReadFromJsonAsync<AssessmentCorrectionStatusProjection.View>(ApiJson);

        view!.State.Should().Be(AssessmentCorrectionStatusProjection.DisplayState.Ambiguous);
        view.AuthoritativeAssessmentId.Should().BeNull();
    }

    private async Task SeedApprovedSuccessorAsync(
        Guid originalAssessmentId,
        Guid supersessionId,
        Guid correctedAssessmentId,
        Guid approvalId,
        DateTimeOffset recordedAt)
    {
        ProjectScopeKey projectScope = ProjectScopeKey.Create(
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject);
        AssessmentCorrectionSupersession row = new()
        {
            SupersessionId = supersessionId,
            OriginalAssessmentId = originalAssessmentId,
            CorrectedAssessmentId = correctedAssessmentId,
            OriginalDescriptorSha256 = DescriptorSha256,
            CorrectedOutputSha256 = new string('c', 64),
            ActorPrincipalId = "operator",
            InvestigationState = AssessmentCorrectionInvestigationState.ApprovedSuccessor,
            RecordedAtUtc = recordedAt,
            SupersessionApprovalId = approvalId,
        };

        Mock<IArchLucidUnitOfWork> work = new(MockBehavior.Loose);

        await _factory.SeedStore.AppendAsync(projectScope, row, work.Object, CancellationToken.None);
    }

    private string MintReaderToken() =>
        JwtLocalSigningIntegrationTestTokens.MintBearerJwt(
            _factory.PrivatePemForTests,
            JwtLocalSigningWebAppFactory.JwtLocalTestIssuer,
            JwtLocalSigningWebAppFactory.JwtLocalTestAudience,
            "assessment correction reader",
            [ArchLucidRoles.Reader],
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject);

    private static async Task<HttpResponseMessage> SendGetAsync(HttpClient client, string token, string path)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("x-tenant-id", ScopeIds.DefaultTenant.ToString("D"));
        request.Headers.Add("x-workspace-id", ScopeIds.DefaultWorkspace.ToString("D"));
        request.Headers.Add("x-project-id", ScopeIds.DefaultProject.ToString("D"));

        return await client.SendAsync(request);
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