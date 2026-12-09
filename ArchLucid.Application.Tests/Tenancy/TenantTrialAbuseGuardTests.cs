using ArchLucid.Application.Tenancy;
using ArchLucid.Application.Tenancy.Trial;
using ArchLucid.Core.Identity;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Tenancy;

[Trait("Category", "Unit")]
public sealed class TenantTrialAbuseGuardTests
{
    [Fact]
    public async Task ValidateIdentityLinkAsync_rejects_entra_oid_longer_than_sql_column()
    {
        Guid tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        const string normalizedEmail = "ADMIN@CUSTOMER.COM";

        Mock<ITrialIdentityUserRepository> trialUsers = new();
        trialUsers
            .Setup(r => r.GetByNormalizedEmailAsync(normalizedEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new TrialIdentityUserRecord
                {
                    Id = Guid.NewGuid(),
                    NormalizedEmail = normalizedEmail,
                    Email = "admin@customer.com",
                });

        Mock<ISelfServiceTrialAbuseRepository> abuseRepository = new();
        abuseRepository
            .Setup(r => r.HasEmailClaimForTenantAsync(normalizedEmail, tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        TenantTrialAbuseGuard sut = new(trialUsers.Object, abuseRepository.Object);

        TenantTrialIdentityLinkPrecheckResult result = await sut.ValidateIdentityLinkAsync(
            new TenantTrialLinkEntraBody
            {
                LocalEmail = "admin@customer.com",
                EntraOid = new string('o', TrialIdentityUserFieldLimits.LinkedEntraOidMaxLength + 1),
            },
            tenantId,
            CancellationToken.None);

        result.Failure.Should().NotBeNull();
        result.Failure!.Outcome.Should().Be(TenantTrialHttpOutcome.ValidationFailed);
        result.Failure.Message.Should().Contain(TrialIdentityUserFieldLimits.LinkedEntraOidMaxLength.ToString());
    }

    [Fact]
    public async Task ValidateIdentityLinkAsync_allows_same_entra_oid_when_casing_differs_from_linked_row()
    {
        Guid tenantId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        const string normalizedEmail = "ADMIN@CUSTOMER.COM";

        Mock<ITrialIdentityUserRepository> trialUsers = new();
        trialUsers
            .Setup(r => r.GetByNormalizedEmailAsync(normalizedEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new TrialIdentityUserRecord
                {
                    Id = Guid.NewGuid(),
                    NormalizedEmail = normalizedEmail,
                    Email = "admin@customer.com",
                    LinkedEntraOid = "oid-home",
                });

        Mock<ISelfServiceTrialAbuseRepository> abuseRepository = new();
        abuseRepository
            .Setup(r => r.HasEmailClaimForTenantAsync(normalizedEmail, tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        TenantTrialAbuseGuard sut = new(trialUsers.Object, abuseRepository.Object);

        TenantTrialIdentityLinkPrecheckResult result = await sut.ValidateIdentityLinkAsync(
            new TenantTrialLinkEntraBody
            {
                LocalEmail = "admin@customer.com",
                EntraOid = "OID-HOME",
            },
            tenantId,
            CancellationToken.None);

        result.Failure.Should().BeNull();
        result.HasIdentityPayload.Should().BeTrue();
        result.NormalizedLocalEmail.Should().Be(normalizedEmail);
    }

    [Fact]
    public async Task ValidateIdentityLinkAsync_returns_no_payload_when_email_and_oid_missing()
    {
        TenantTrialAbuseGuard sut = new(Mock.Of<ITrialIdentityUserRepository>(), Mock.Of<ISelfServiceTrialAbuseRepository>());

        TenantTrialIdentityLinkPrecheckResult result = await sut.ValidateIdentityLinkAsync(
            new TenantTrialLinkEntraBody { LocalEmail = "  ", EntraOid = "" },
            Guid.NewGuid(),
            CancellationToken.None);

        result.HasIdentityPayload.Should().BeFalse();
        result.Failure.Should().BeNull();
    }

    [Fact]
    public async Task ValidateIdentityLinkAsync_rejects_conflicting_linked_entra_oid()
    {
        Guid tenantId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        const string normalizedEmail = "USER@CUSTOMER.COM";

        Mock<ITrialIdentityUserRepository> trialUsers = new();
        trialUsers
            .Setup(r => r.GetByNormalizedEmailAsync(normalizedEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new TrialIdentityUserRecord
                {
                    Id = Guid.NewGuid(),
                    NormalizedEmail = normalizedEmail,
                    Email = "user@customer.com",
                    LinkedEntraOid = "existing-oid",
                });

        Mock<ISelfServiceTrialAbuseRepository> abuseRepository = new();
        abuseRepository
            .Setup(r => r.HasEmailClaimForTenantAsync(normalizedEmail, tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        TenantTrialAbuseGuard sut = new(trialUsers.Object, abuseRepository.Object);

        TenantTrialIdentityLinkPrecheckResult result = await sut.ValidateIdentityLinkAsync(
            new TenantTrialLinkEntraBody
            {
                LocalEmail = "user@customer.com",
                EntraOid = "different-oid",
            },
            tenantId,
            CancellationToken.None);

        result.Failure.Should().NotBeNull();
        result.Failure!.Outcome.Should().Be(TenantTrialHttpOutcome.Conflict);
    }

    [Fact]
    public async Task ValidateIdentityLinkAsync_rejects_when_email_not_claimed_for_tenant()
    {
        Guid tenantId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        const string normalizedEmail = "NEW@CUSTOMER.COM";

        Mock<ITrialIdentityUserRepository> trialUsers = new();
        trialUsers
            .Setup(r => r.GetByNormalizedEmailAsync(normalizedEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new TrialIdentityUserRecord
                {
                    Id = Guid.NewGuid(),
                    NormalizedEmail = normalizedEmail,
                    Email = "new@customer.com",
                });

        Mock<ISelfServiceTrialAbuseRepository> abuseRepository = new();
        abuseRepository
            .Setup(r => r.HasEmailClaimForTenantAsync(normalizedEmail, tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        TenantTrialAbuseGuard sut = new(trialUsers.Object, abuseRepository.Object);

        TenantTrialIdentityLinkPrecheckResult result = await sut.ValidateIdentityLinkAsync(
            new TenantTrialLinkEntraBody
            {
                LocalEmail = "new@customer.com",
                EntraOid = "oid-1",
            },
            tenantId,
            CancellationToken.None);

        result.Failure.Should().NotBeNull();
        result.Failure!.Outcome.Should().Be(TenantTrialHttpOutcome.ValidationFailed);
        abuseRepository.Verify(
            r => r.HasEmailClaimForTenantAsync(normalizedEmail, tenantId, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
