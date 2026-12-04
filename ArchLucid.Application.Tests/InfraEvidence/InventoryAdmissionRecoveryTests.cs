using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.Configuration;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class InventoryAdmissionRecoveryTests
{
    [Fact]
    public async Task Recovery_does_not_open_the_admission_path_when_durable_recovery_is_disabled()
    {
        var jobs = new Mock<ISecureNowAnalysisRecoveryJobs>(MockBehavior.Strict);
        var service = Build(jobs, new AnalysisStageExecutionOptions { EnableDurableSecureNowRecovery = false });

        Assert.Empty(await service.ReconcileInventoryAdmissionsAsync(Guid.NewGuid(), false, CancellationToken.None));
        jobs.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Recovery_admits_with_the_existing_pinned_policy_and_cancellation()
    {
        Guid tenant = Guid.NewGuid();
        using CancellationTokenSource cancel = new();
        var jobs = new Mock<ISecureNowAnalysisRecoveryJobs>(MockBehavior.Strict);
        var options = new AnalysisStageExecutionOptions { EnableDurableSecureNowRecovery = true };
        var service = Build(jobs, options);
        var expected = new SecureNowAnalysisRecoveryJob { TenantId = tenant, SnapshotId = Guid.NewGuid() };
        jobs.Setup(x => x.ReconcileInventoryAdmissionsAsync(tenant,
            It.Is<SecureNowAnalysisRecoveryAdmission>(m => m.FullRecompute && m.InputVersion.Length == 64
                && m.RunTimeoutSeconds == (int)options.GetSecureNowRunTimeout().TotalSeconds),
            cancel.Token)).ReturnsAsync([expected]);

        var result = await service.ReconcileInventoryAdmissionsAsync(tenant, true, cancel.Token);

        Assert.Same(expected, Assert.Single(result));
        jobs.VerifyAll();
    }

    private static SecureNowAnalysisDurableRecovery Build(Mock<ISecureNowAnalysisRecoveryJobs> jobs, AnalysisStageExecutionOptions options)
    {
        var monitor = new Mock<IOptionsMonitor<AnalysisStageExecutionOptions>>(MockBehavior.Strict);
        monitor.SetupGet(m => m.CurrentValue).Returns(options);
        return new(jobs.Object, Mock.Of<IAnalysisRecoveryRepository>(), monitor.Object,
            TimeProvider.System, NullLogger<SecureNowAnalysisDurableRecovery>.Instance);
    }
}
