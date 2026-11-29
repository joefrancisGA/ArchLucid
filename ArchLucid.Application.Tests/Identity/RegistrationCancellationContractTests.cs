using ArchLucid.Application.Identity;
using ArchLucid.Application.Tenancy;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Identity;
using ArchLucid.Core.Tenancy;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Identity;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RegistrationCancellationContractTests
{
    [Fact]
    public async Task Cancellation_propagates_without_a_false_internal_failure_audit()
    {
        Mock<IAuditService> audit = new();
        Mock<ITenantProvisioningService> provisioning = new();
        using CancellationTokenSource source = new();
        CancellationToken token = source.Token;
        provisioning.Setup(p => p.ProvisionAsync(It.IsAny<TenantProvisioningRequest>(), token))
            .Returns(() =>
            {
                source.Cancel();
                return Task.FromCanceled<TenantProvisioningResult>(token);
            });
        RegistrationApplicationService sut = CreateSut(provisioning.Object, audit.Object);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            sut.RegisterAsync(CreateRequest(), token));

        Assert.Equal(token, error.CancellationToken);
        audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.TrialRegistrationFailed),
            It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task Non_cancellation_failure_is_still_audited_and_mapped()
    {
        Mock<IAuditService> audit = new();
        Mock<ITenantProvisioningService> provisioning = new();
        provisioning.Setup(p => p.ProvisionAsync(It.IsAny<TenantProvisioningRequest>(), CancellationToken.None))
            .ThrowsAsync(new IOException("synthetic test failure"));
        RegistrationApplicationService sut = CreateSut(provisioning.Object, audit.Object);

        RegistrationResult result = await sut.RegisterAsync(CreateRequest(), CancellationToken.None);

        Assert.Equal(RegistrationOutcome.InternalError, result.Outcome);
        audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.TrialRegistrationFailed),
            CancellationToken.None), Times.Once());
    }

    private static TenantSelfRegistrationRequest CreateRequest() =>
        new() { OrganizationName = "Example", AdminEmail = "member@example.test" };

    private static RegistrationApplicationService CreateSut(ITenantProvisioningService provisioning, IAuditService audit)
    {
        Mock<ISelfServiceTrialAbusePolicy> abusePolicy = new();
        abusePolicy.Setup(p => p.EvaluateAsync(It.IsAny<SelfServiceTrialAbuseEvaluationRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SelfServiceTrialAbuseEvaluation.Allow());
        return new RegistrationApplicationService(
            provisioning, Mock.Of<ITenantRepository>(), audit, Mock.Of<ITrialTenantBootstrapService>(),
            abusePolicy.Object, Options.Create(new PublicSignupOptions { Mode = PublicSignupMode.PublicSelfService }),
            TimeProvider.System);
    }
}
