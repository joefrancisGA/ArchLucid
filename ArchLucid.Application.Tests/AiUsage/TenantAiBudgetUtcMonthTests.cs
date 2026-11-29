using System.Globalization;

using ArchLucid.Application.AiUsage;
using ArchLucid.Core.AiProviders;
using ArchLucid.Core.AiUsage;
using ArchLucid.Core.Billing;
using ArchLucid.Core.Budgeting;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Tenancy;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.AiUsage;

[Trait("Category", "Unit")]
public sealed class TenantAiBudgetUtcMonthTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("th-TH")]
    public async Task Trial_budget_reads_the_same_utc_month_under_different_host_calendars(string culture)
    {
        Guid tenantId = Guid.NewGuid();
        Mock<ITenantRepository> tenants = new(MockBehavior.Strict);
        tenants.Setup(repo => repo.GetByIdAsync(tenantId, CancellationToken.None))
            .ReturnsAsync(new TenantRecord { Id = tenantId, TrialStatus = TrialLifecycleStatus.Active });
        Mock<ITenantAiBudgetPolicyRepository> overrides = new();
        Mock<ILlmTenantBudgetRepository> budget = new();
        budget.Setup(repo => repo.GetOrCreateAsync(tenantId, LlmBudgetPeriod.Monthly, It.IsAny<string>(), CancellationToken.None))
            .ReturnsAsync((Guid _, LlmBudgetPeriod _, string key, CancellationToken _) =>
                new LlmTenantBudgetStateReadModel { CommittedUsd = key == "2026-11" ? 10m : 0m });
        Mock<IOptionsMonitor<AiUsageControlsOptions>> controls = new();
        controls.Setup(x => x.CurrentValue).Returns(
            new AiUsageControlsOptions { TrialMode = true, HardStopEnabled = true, DefaultTrialAiBudgetUsd = 10m });
        Mock<IOptionsMonitor<LlmMonthlyTenantDollarBudgetOptions>> monthly = new();
        monthly.Setup(x => x.CurrentValue).Returns(new LlmMonthlyTenantDollarBudgetOptions());
        TenantAiBudgetPolicyResolver resolver = new(
            tenants.Object,
            Mock.Of<IBillingLedger>(),
            overrides.Object,
            budget.Object,
            Mock.Of<ITenantAzureOpenAiConnectionRepository>(),
            controls.Object,
            monthly.Object,
            new ConfigurationBuilder().Build(),
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero)));

        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            TenantAiBudgetPolicySnapshot snapshot = await resolver.ResolveAsync(tenantId, CancellationToken.None);

            budget.Verify(repo => repo.GetOrCreateAsync(tenantId, LlmBudgetPeriod.Monthly, "2026-11", CancellationToken.None), Times.Once);
            Assert.Equal(10m, snapshot.UsedAmountUsd);
            Assert.Equal(0m, snapshot.RemainingAmountUsd);
            Assert.True(snapshot.BlocksAdditionalLlmExecution);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
