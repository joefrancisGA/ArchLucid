using ArchLucid.Application.Identity;
using ArchLucid.Core.Identity;

using Moq;

namespace ArchLucid.Application.Tests.Identity;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantAuthDomainActivationReadinessTests
{
    [Theory]
    [InlineData(AuthDomainEnforcementMode.SsoOptional, false)]
    [InlineData(AuthDomainEnforcementMode.SsoRequiredForVerifiedDomain, true)]
    public async Task Readiness_blocks_modes_that_the_tenant_activation_command_rejects(
        AuthDomainEnforcementMode mode,
        bool hasPlatformRecovery)
    {
        (TenantAuthDomainEnforcementService service, Guid tenantId) = CreateService(mode, hasPlatformRecovery);

        TenantAuthDomainEnforcementReadiness result =
            await service.GetEnforcementReadinessAsync(tenantId, Domain, CancellationToken.None);
        InvalidOperationException rejection = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.EnableEnforcementAsync(tenantId, Domain, true, CancellationToken.None));

        Assert.False(result.CanEnableEnforcement);
        Assert.True(result.BlockEnforcement);
        Assert.Equal(rejection.Message, result.BlockReason);
        Assert.Equal(hasPlatformRecovery, result.HasRecoveryRoute);
    }

    [Fact]
    public async Task Readiness_still_allows_verified_tenant_recovery_mode()
    {
        (TenantAuthDomainEnforcementService service, Guid tenantId) =
            CreateService(AuthDomainEnforcementMode.SsoRequiredWithRecoveryException, false);

        TenantAuthDomainEnforcementReadiness result =
            await service.GetEnforcementReadinessAsync(tenantId, Domain, CancellationToken.None);

        Assert.True(result.CanEnableEnforcement);
        Assert.True(result.HasRecoveryRoute);
        Assert.False(result.BlockEnforcement);
        Assert.Null(result.BlockReason);
    }

    private const string Domain = "enterprise.example";

    private static (TenantAuthDomainEnforcementService Service, Guid TenantId) CreateService(
        AuthDomainEnforcementMode mode,
        bool hasPlatformRecovery)
    {
        Guid tenantId = Guid.NewGuid();
        DateTimeOffset now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
        var domains = new Mock<ITenantSignInEmailDomainRepository>(MockBehavior.Strict);
        var admins = new Mock<ITenantSignInEmailDomainRecoveryAdminRepository>(MockBehavior.Strict);
        var providers = new Mock<ITenantIdentityProviderConfigurationRepository>(MockBehavior.Strict);
        var grants = new Mock<IPlatformTenantAuthRecoveryGrantRepository>(MockBehavior.Strict);
        var memberships = new Mock<IWorkspaceMembershipRepository>(MockBehavior.Strict);
        var clock = new Mock<TimeProvider>();
        clock.Setup(x => x.GetUtcNow()).Returns(now);

        domains.Setup(x => x.TryGetAsync(tenantId, Domain, CancellationToken.None))
            .ReturnsAsync(new TenantSignInEmailDomainRecord
            {
                TenantId = tenantId,
                NormalizedDomain = Domain,
                VerificationStatus = AuthDomainVerificationStatus.Verified,
                EnforcementMode = mode,
                AllowEmailOtpRecovery = mode == AuthDomainEnforcementMode.SsoRequiredWithRecoveryException,
                RoutingTestPassedUtc = now
            });
        providers.Setup(x => x.TryGetAsync(tenantId, CancellationToken.None))
            .ReturnsAsync(new TenantIdentityProviderConfigurationRecord { TenantId = tenantId, IsActive = true });
        admins.Setup(x => x.ListByDomainAsync(tenantId, Domain, CancellationToken.None))
            .ReturnsAsync(new List<TenantSignInEmailDomainRecoveryAdminRecord>
            {
                new() { TenantId = tenantId, NormalizedDomain = Domain, AuthenticationVerifiedUtc = now }
            });
        grants.Setup(x => x.GetActiveByTenantAndDomainAsync(tenantId, Domain, now, CancellationToken.None))
            .ReturnsAsync(hasPlatformRecovery
                ? new PlatformTenantAuthRecoveryGrantRecord
                {
                    TenantId = tenantId, NormalizedDomain = Domain, ExpiresUtc = now.AddHours(1)
                }
                : null);
        memberships.Setup(x => x.CountActivePrivilegedMembersByTenantAsync(tenantId, CancellationToken.None))
            .ReturnsAsync(2);

        return (new TenantAuthDomainEnforcementService(
            domains.Object, admins.Object, providers.Object, grants.Object, memberships.Object, clock.Object), tenantId);
    }
}
