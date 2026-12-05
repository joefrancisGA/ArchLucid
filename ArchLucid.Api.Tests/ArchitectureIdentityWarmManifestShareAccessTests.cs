using System.Security.Claims;

using ArchLucid.Api.Auth.Services;
using ArchLucid.Api.Controllers.Architecture;
using ArchLucid.Api.Support;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Common;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Caching;
using ArchLucid.Persistence.Coordination.Caching;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Repositories;
using ArchLucid.TestSupport.SealedManifest;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureIdentityWarmManifestShareAccessTests
{
    [Fact]
    public async Task Revoked_reader_cannot_hydrate_identity_or_access_the_warm_manifest()
    {
        const string actorId = "jwt:test:reader";
        Guid architectureId = Guid.NewGuid();
        Guid manifestId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        CancellationToken ct = CancellationToken.None;
        List<string> boundaryCalls = [];
        bool shareActive = true;

        Mock<IActorContext> actor = new(MockBehavior.Strict);
        actor.Setup(a => a.GetActorId()).Returns(actorId);
        Mock<IScopeContextProvider> scopeProvider = new(MockBehavior.Strict);
        scopeProvider.Setup(s => s.GetCurrentScope()).Returns(scope);
        Mock<IArchitectureShareAccessService> shares = new(MockBehavior.Strict);
        shares.Setup(s => s.EvaluateAsync(scope, architectureId, actorId, true, false, false, ct))
            .ReturnsAsync(() =>
            {
                boundaryCalls.Add("share");
                return new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = shareActive };
            });

        Mock<IArchitectureIdentityService> identities = new(MockBehavior.Strict);
        identities.Setup(s => s.GetIdentityAsync(scope, architectureId, actorId, ct))
            .ReturnsAsync(() =>
            {
                boundaryCalls.Add("identity");
                return new ArchitectureIdentityDetail { ArchitectureId = architectureId, LatestSealedManifestId = manifestId };
            });
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        runs.Setup(r => r.GetCommittedRunIdByGoldenManifestIdAsync(scope, architectureId, manifestId, Guid.Empty, ct))
            .ReturnsAsync(() =>
            {
                boundaryCalls.Add("run-binding");
                return runId;
            });

        ServiceCollection services = new();
        services.AddLogging();
        services.AddHybridCache();
        await using ServiceProvider provider = services.BuildServiceProvider();
        HybridHotPathReadCache hotCache = new(provider.GetRequiredService<HybridCache>(),
            provider.GetRequiredService<IOptionsMonitor<HotPathCacheOptions>>(),
            NullLogger<HybridHotPathReadCache>.Instance);
        Mock<IHotPathReadCache> cache = new(MockBehavior.Strict);
        cache.Setup(c => c.GetOrCreateAsync(HotPathCacheKeys.Manifest(scope, manifestId),
                It.IsAny<Func<CancellationToken, Task<ManifestDocument?>>>(), ct, null))
            .Returns((string key, Func<CancellationToken, Task<ManifestDocument?>> factory,
                CancellationToken token, int? ttl) =>
            {
                boundaryCalls.Add("manifest-cache");
                return hotCache.GetOrCreateAsync(key, factory, token, ttl);
            });
        Mock<IGoldenManifestRepository> manifests = new(MockBehavior.Strict);
        manifests.Setup(m => m.GetByIdAsync(scope, manifestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ManifestDocument
            {
                ManifestId = manifestId,
                RunId = runId,
                ManifestHash = "sealed-test-manifest",
            });

        IAuditService audit = Mock.Of<IAuditService>();
        ArchitecturesController controller = new(
            scopeProvider.Object,
            actor.Object,
            identities.Object,
            Mock.Of<IArchitectureInventoryBindingService>(),
            new ArchitectureInventoryBindingAuditSupport(audit, NullLogger<ArchitectureInventoryBindingAuditSupport>.Instance),
            Mock.Of<IArchitectureShareService>(),
            new ArchitectureShareAuditSupport(audit, NullLogger<ArchitectureShareAuditSupport>.Instance),
            new ArchitectureShareAccessGate(shares.Object, actor.Object, runs.Object),
            Mock.Of<IArchitectureSealDeltaService>(),
            audit,
            runs.Object,
            new CachingGoldenManifestRepository(manifests.Object, cache.Object),
            SealedManifestHashTestSupport.CreateManifestHashService("sealed-test-manifest"),
            SealedManifestHashTestSupport.CreateRunDetailQueryServiceWithoutCommittedRuns(),
            SealedManifestHashTestSupport.CreateAuthorityQueryServiceForAnyRun(),
            shares.Object,
            Mock.Of<IAuthenticatedPlatformUserResolver>(),
            Mock.Of<IArchitectureRestrictToSharesService>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Reader")], "test")),
                },
            },
        };

        async Task AssertAuthorizedReadAsync()
        {
            boundaryCalls.Clear();
            OkObjectResult response = Assert.IsType<OkObjectResult>(await controller.GetArchitecture(architectureId, ct));
            ArchitectureIdentityDetail detail = Assert.IsType<ArchitectureIdentityDetail>(response.Value);
            Assert.Equal(architectureId, detail.ArchitectureId);
            Assert.Equal(manifestId, detail.LatestSealedManifestId);
            Assert.Equal(new[] { "share", "identity", "run-binding", "manifest-cache" }, boundaryCalls);
        }

        await AssertAuthorizedReadAsync();
        await AssertAuthorizedReadAsync();
        manifests.Verify(m => m.GetByIdAsync(scope, manifestId, It.IsAny<CancellationToken>()), Times.Once);

        shareActive = false;
        boundaryCalls.Clear();
        ObjectResult denied = Assert.IsType<ObjectResult>(await controller.GetArchitecture(architectureId, ct));
        Assert.Equal(StatusCodes.Status404NotFound, denied.StatusCode);
        Assert.Equal(new[] { "share" }, boundaryCalls);

        // Regrant to prove denial did not depend on a cache miss or eviction.
        shareActive = true;
        await AssertAuthorizedReadAsync();
        manifests.Verify(m => m.GetByIdAsync(scope, manifestId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
