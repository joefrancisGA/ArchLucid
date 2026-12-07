using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace ArchLucid.Api.Tests.InfraEvidence;

[Collection("ArchLucidEnvMutation")]
[Trait("Suite", "Core")]
[Trait("Category", "Integration")]
public sealed class OperationalDnsCoverageHttpTests(JwtLocalSigningWebAppFactory factory)
    : IClassFixture<JwtLocalSigningWebAppFactory>
{
    private static readonly OperationalDependencyScope Scope = new(
        ScopeIds.DefaultTenant, ScopeIds.DefaultWorkspace, ScopeIds.DefaultProject);
    private const string Subscription = "21ecf57d-0bd3-4c3c-9cd4-485f26562d1a";
    private const string Site = "/subscriptions/" + Subscription + "/resourcegroups/dns-coverage-fixture/providers/microsoft.web/sites/orders";
    private const string Service = "arm:" + Site;
    private const string EnvironmentName = "staging";
    private const string Version = "dns-coverage-harness-v1";
    private const string KeyId = "fixture-dns-observer";

    [Fact]
    public async Task Mounted_inventory_accepts_exact_signed_dns_coverage_but_not_expired_or_partial_evidence()
    {
        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        DirectoryInfo spool = Directory.CreateTempSubdirectory("fnd118-mounted-dns-");
        try
        {
            string section = SignedOperationalDnsCoverageSource.Section;
            string coordinate = $"{section}:Scopes:{Scope.TenantId:N}:{Scope.WorkspaceId:N}:{Scope.ProjectId:N}";
            var configuration = new Dictionary<string, string?>
            {
                [$"{section}:Enabled"] = "true",
                [$"{section}:SpoolRoot"] = spool.FullName,
                [$"{coordinate}:Enabled"] = "true",
                [$"{coordinate}:KeyId"] = KeyId,
                [$"{coordinate}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            };
            string folder = Directory.CreateDirectory(Path.Combine(spool.FullName, Scope.TenantId.ToString("N"),
                Scope.WorkspaceId.ToString("N"), Scope.ProjectId.ToString("N"))).FullName;

            var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            var observedAt = now.AddMinutes(-4);
            var from = now.AddMinutes(-5);
            var to = now.AddMinutes(-2);
            var full = Inventory(Guid.NewGuid(), observedAt, AzureInventoryCaptureStatus.Succeeded);
            var partial = Inventory(Guid.NewGuid(), observedAt, AzureInventoryCaptureStatus.Partial);

            using var host = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(configuration));
                builder.ConfigureTestServices(services => RegisterRepositories(services, full, partial));
            });
            using var client = host.CreateClient();
            string route = Route(full.Header.SnapshotId, from, to);
            using var anonymous = await client.GetAsync(route);
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
                factory.MintLocalBearerJwt("Scoped DNS fixture reader", [ArchLucidRoles.Reader]));

            await AssertUnknownAsync(route, full.Header.SnapshotId);

            OperationalDnsCoverageReceipt exact = Receipt(full.Header.SnapshotId);
            string evidenceId = await PublishAsync(exact);
            var positive = await ReadAsync(client, route);
            Assert.Equal(Service, positive.ServiceId);
            Assert.Equal(full.Header.SnapshotId, Assert.Single(positive.Sources).SnapshotId);
            var dns = Assert.Single(positive.Classes, row => row.DependencyClass == "DnsConfiguration");
            Assert.True(dns.CanAssertScopedAbsence);
            Assert.Equal("no-dependency-observed", dns.Status);
            Assert.Equal(evidenceId, Assert.Single(dns.Checks).RecordId);
            Assert.Contains("DnsConfiguration: no-dependency-observed", positive.ReportMarkdown, StringComparison.Ordinal);
            Assert.Contains("DnsConfiguration: no-dependency-observed", positive.DiagramMermaid, StringComparison.Ordinal);
            var identity = Assert.Single(positive.Classes, row => row.DependencyClass == "Identity");
            Assert.False(identity.CanAssertScopedAbsence);
            Assert.Empty(identity.Checks);

            string expiredEvidence = await PublishAsync(exact with { ExpiresAt = now });
            await AssertUnknownAsync(route, full.Header.SnapshotId, evidenceId, expiredEvidence);

            string incompleteEvidence = await PublishAsync(exact with { AllResolverPathsChecked = false });
            await AssertUnknownAsync(route, full.Header.SnapshotId, evidenceId, incompleteEvidence);

            string partialEvidence = await PublishAsync(Receipt(partial.Header.SnapshotId));
            await AssertUnknownAsync(Route(partial.Header.SnapshotId, from, to), partial.Header.SnapshotId, partialEvidence);

            OperationalDnsCoverageReceipt Receipt(Guid snapshotId) => new(
                new(Scope, new(OperationalDependencySource.AzureInventory, snapshotId, Version, observedAt.UtcDateTime),
                    Service, EnvironmentName, from, to),
                now.AddMinutes(-1), now.AddMinutes(7), AllResolverPathsChecked: true, PermissionsVerified: true,
                DependencyObserved: false, EvidenceId: "synthetic-observer-record");

            async Task<string> PublishAsync(OperationalDnsCoverageReceipt receipt)
            {
                var proof = new OperationalDnsCoverageAttestation(SignedOperationalDnsCoverageSource.Purpose, 1, receipt);
                byte[] payload = JsonSerializer.SerializeToUtf8Bytes(proof);
                byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
                await File.WriteAllBytesAsync(
                    Path.Combine(folder, receipt.Context.Source.SnapshotId.ToString("N") + SignedOperationalDnsCoverageSource.Suffix),
                    JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope(KeyId, payload, signature)));
                return $"signed-dns-coverage:sha256:{Convert.ToHexStringLower(SHA256.HashData(payload))}";
            }

            async Task AssertUnknownAsync(string url, Guid snapshotId, params string[] excludedEvidenceIds)
            {
                var report = await ReadAsync(client, url);
                Assert.Equal(snapshotId, Assert.Single(report.Sources).SnapshotId);
                var row = Assert.Single(report.Classes, item => item.DependencyClass == "DnsConfiguration");
                Assert.Equal("unknown", row.Status);
                Assert.False(row.CanAssertScopedAbsence);
                Assert.Empty(row.Checks);
                Assert.Contains("DnsConfiguration: unknown", report.ReportMarkdown, StringComparison.Ordinal);
                Assert.Contains("DnsConfiguration: unknown", report.DiagramMermaid, StringComparison.Ordinal);
                foreach (string evidence in excludedEvidenceIds)
                {
                    Assert.DoesNotContain(evidence, report.ReportMarkdown, StringComparison.Ordinal);
                    Assert.DoesNotContain(evidence, report.DiagramMermaid, StringComparison.Ordinal);
                }
            }
        }
        finally
        {
            spool.Delete(recursive: true);
        }
    }

    private static async Task<OperationalDependencyCoverageAssessment> ReadAsync(HttpClient client, string route)
    {
        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var coverage = Assert.IsType<OperationalDependencyCoverageResponse>(
            await response.Content.ReadFromJsonAsync<OperationalDependencyCoverageResponse>());
        return Assert.IsType<OperationalDependencyCoverageAssessment>(coverage.Assessment);
    }

    private static string Route(Guid snapshot, DateTimeOffset from, DateTimeOffset to) =>
        $"/v1/infra-evidence/snapshots/{snapshot:D}/operational-dependency-coverage?serviceId={Uri.EscapeDataString(Service)}"
        + $"&environment={EnvironmentName}&fromUtc={Timestamp(from)}&toUtc={Timestamp(to)}&dependencyClasses=DnsConfiguration,Identity";

    private static string Timestamp(DateTimeOffset value) => Uri.EscapeDataString(value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));

    private static AzureInventorySnapshotDetailReadModel Inventory(Guid id, DateTimeOffset observed, AzureInventoryCaptureStatus status) =>
        new()
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = id, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
                SubscriptionId = Subscription, CaptureVersion = Version, CapturedUtc = observed.UtcDateTime, CaptureStatus = status,
                ResourceCount = 1,
            },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = Guid.NewGuid(), SnapshotId = id, TenantId = Scope.TenantId,
                    AzureResourceId = Site, ResourceType = "Microsoft.Web/sites", SubscriptionId = Subscription,
                },
            ],
        };

    private static void RegisterRepositories(IServiceCollection services, params AzureInventorySnapshotDetailReadModel[] captures)
    {
        Mock<ITenantRepository> tenants = new();
        tenants.Setup(r => r.GetByIdAsync(Scope.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantRecord { Id = Scope.TenantId, Tier = TenantTier.Standard });

        Mock<IAzureInventorySnapshotRepository> inventory = new(MockBehavior.Strict);
        Mock<IArchitectureDiagramReconciliationRepository> citations = new(MockBehavior.Strict);
        foreach (var capture in captures)
        {
            Guid id = capture.Header.SnapshotId;
            inventory.Setup(r => r.TryGetBySnapshotIdAsync(It.Is<ScopeContext>(s => Matches(s)), id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(capture.Header);
            inventory.Setup(r => r.TryGetCanonicalSnapshotDetailAsync(It.Is<ScopeContext>(s => Matches(s)), id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(capture);
            citations.Setup(r => r.ListRunIdsBySnapshotAsync(Scope.TenantId, id, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        }

        services.AddSingleton(tenants.Object);
        services.AddSingleton(inventory.Object);
        services.AddSingleton(citations.Object);
    }

    private static bool Matches(ScopeContext scope) =>
        scope.TenantId == Scope.TenantId && scope.WorkspaceId == Scope.WorkspaceId && scope.ProjectId == Scope.ProjectId;
}
