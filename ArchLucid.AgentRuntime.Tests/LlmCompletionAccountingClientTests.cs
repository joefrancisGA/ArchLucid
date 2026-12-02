using System.Collections.Immutable;
using System.Diagnostics.Metrics;

using ArchLucid.AgentRuntime.Tests.Support;
using ArchLucid.Application.Budgeting;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Budgeting;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Llm.Redaction;
using ArchLucid.Core.Metering;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.AgentRuntime.Tests;

/// <summary>
///     Unit tests for <see cref="LlmCompletionAccountingClient" /> — quota/redaction wrapping and token metering (circuit
///     breaking and HTTP retries live on outer decorators such as <c>CircuitBreakingAgentCompletionClient</c>).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class LlmCompletionAccountingClientTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Customer_completion_keeps_usage_metering_without_managed_budget_pressure(bool stream)
    {
        Guid tenant = Guid.NewGuid();
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner.Setup(c => c.CompleteJsonAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                AzureOpenAiCompletionClient.SeedLastCompletionTokenUsageForTests(10, 20);
                return Task.FromResult("{}");
            });
        Mock<ILlmCostEstimator> cost = new();
        cost.Setup(e => e.EstimateUsd(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns(1m);
        Mock<IUsageMeteringService> metering = new();
        InMemoryLlmTenantBudgetRepository daily = new();
        InMemoryLlmTenantBudgetRepository monthly = new();
        LlmCompletionAccountingClient sut = CreateClient(inner.Object, tenant, usageMetering: metering.Object,
            dailyBudgetOptions: new LlmDailyTenantTokenWindowOptions
            {
                Enabled = true, HardCutoffTokensPerUtcDay = 1_000, AssumedMaxTotalTokensPerRequest = 100,
            },
            dailyBudgetRepository: daily,
            monthlyBudgetOptions: new LlmMonthlyTenantDollarBudgetOptions
            {
                Enabled = true, IncludedUsdPerUtcMonth = 0.1m, HardCutoffUsdPerUtcMonth = 0.1m,
            },
            monthlyBudgetRepository: monthly, costEstimator: cost.Object, usesCustomerCredential: true);

        if (stream)
        {
            await foreach (string _ in sut.StreamJsonAsync("sys", "user")) { }
        }
        else
        {
            (await sut.CompleteJsonAsync("sys", "user")).Should().Be("{}");
        }

        DateTime utc = DateTime.UtcNow;
        LlmTenantBudgetStateReadModel dailyRow = await daily.GetOrCreateAsync(
            tenant, LlmBudgetPeriod.Daily, utc.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            CancellationToken.None);
        LlmTenantBudgetStateReadModel monthlyRow = await monthly.GetOrCreateAsync(
            tenant, LlmBudgetPeriod.Monthly, utc.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture),
            CancellationToken.None);
        dailyRow.TotalTokenPressure.Should().Be(0);
        monthlyRow.TotalUsdPressure.Should().Be(0);
        metering.Verify(m => m.RecordAsync(
            It.Is<UsageEvent>(e => e.TenantId == tenant && e.Kind == UsageMeterKind.LlmPromptTokens && e.Quantity == 10),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_quota_exceeded_before_inner_does_not_invoke_inner()
    {
        Guid tenant = Guid.NewGuid();
        LlmTokenQuotaOptions quotaOpts = new()
        {
            Enabled = true,
            WindowMinutes = 60,
            MaxPromptTokensPerTenantPerWindow = 50,
            AssumedMaxPromptTokensPerRequest = 10
        };

        LlmTokenQuotaWindowTracker quotaTracker = new(new FixedValueOptionsMonitor<LlmTokenQuotaOptions>(quotaOpts));
        quotaTracker.RecordUsage(tenant, 45, 0);

        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner.Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("{}");

        LlmCompletionAccountingClient sut = CreateClient(inner.Object, tenant, quotaTracker, clientQuotaOptions: quotaOpts);

        Func<Task> act = async () =>
            await sut.CompleteJsonAsync("sys", "user", cancellationToken: CancellationToken.None);

        await act.Should().ThrowAsync<LlmTokenQuotaExceededException>();
        inner.Verify(
            c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Preflight_rejection_does_not_leave_daily_or_monthly_holds(bool stream, bool rejectAtMonthlyBudget)
    {
        Guid tenant = Guid.NewGuid();
        LlmTokenQuotaOptions quota = new()
        {
            Enabled = !rejectAtMonthlyBudget,
            WindowMinutes = 60,
            MaxPromptTokensPerTenantPerWindow = 50,
            AssumedMaxPromptTokensPerRequest = 10
        };
        LlmTokenQuotaWindowTracker quotaTracker = new(new FixedValueOptionsMonitor<LlmTokenQuotaOptions>(quota));
        quotaTracker.RecordUsage(tenant, 45, 0);

        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        Mock<ILlmCostEstimator> cost = new();
        cost.Setup(e => e.EstimateUsd(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns(0.25m);
        InMemoryLlmTenantBudgetRepository daily = new();
        InMemoryLlmTenantBudgetRepository monthly = new();
        LlmCompletionAccountingClient sut = CreateClient(
            inner.Object, tenant, quotaTracker, clientQuotaOptions: quota,
            dailyBudgetOptions: new LlmDailyTenantTokenWindowOptions
            {
                Enabled = true,
                HardCutoffTokensPerUtcDay = 1_000,
                AssumedMaxTotalTokensPerRequest = 100
            },
            dailyBudgetRepository: daily,
            monthlyBudgetOptions: new LlmMonthlyTenantDollarBudgetOptions
            {
                Enabled = true,
                IncludedUsdPerUtcMonth = rejectAtMonthlyBudget ? 0.10m : 50m,
                HardCutoffUsdPerUtcMonth = rejectAtMonthlyBudget ? 0.10m : 75m
            },
            monthlyBudgetRepository: monthly,
            costEstimator: cost.Object);

        DateTime utc = DateTime.UtcNow;
        Func<Task> act = async () =>
        {
            if (stream)
            {
                await using IAsyncEnumerator<string> enumerator = sut.StreamJsonAsync("s", "u").GetAsyncEnumerator();
                await enumerator.MoveNextAsync();
            }
            else
            {
                await sut.CompleteJsonAsync("s", "u");
            }
        };

        await act.Should().ThrowAsync<LlmTokenQuotaExceededException>();
        inner.Verify(
            c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()),
            Times.Never);

        LlmTenantBudgetStateReadModel dailyRow = await daily.GetOrCreateAsync(
            tenant, LlmBudgetPeriod.Daily, utc.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            CancellationToken.None);
        LlmTenantBudgetStateReadModel monthlyRow = await monthly.GetOrCreateAsync(
            tenant, LlmBudgetPeriod.Monthly, utc.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture),
            CancellationToken.None);

        dailyRow.TotalTokenPressure.Should().Be(0);
        monthlyRow.TotalUsdPressure.Should().Be(0);
    }

    [Fact]
    public async Task CompleteJsonAsync_records_dimensional_token_metrics_with_scoped_tags()
    {
        Guid tenant = Guid.NewGuid();
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner.Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                AzureOpenAiCompletionClient.SeedLastCompletionTokenUsageForTests(10, 20);
                return Task.FromResult("{}");
            });

        LlmCompletionAccountingClient sut = CreateClient(inner.Object, tenant);

        using MeterListener meterListener = new();
        int dimensionalMeasurements = 0;
        meterListener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == ArchLucidInstrumentation.MeterName && instrument.Name == "archlucid.llm.completion_tokens")
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };

        meterListener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) =>
        {
            if (instrument.Name == "archlucid.llm.completion_tokens")
            {
                dimensionalMeasurements++;
                measurement.Should().Be(20);

                KeyValuePair<string, object?>[] tagArray = tags.ToArray();
                tagArray.Single(t => t.Key == "archlucid.llm.consume_role").Value.Should().Be("Topology");
                tagArray.Single(t => t.Key == "archlucid.llm.invoke_kind").Value.Should().Be("Primary");
            }
        });

        meterListener.Start();

        using (LlmAccountingInvocationScope.Begin(AgentType.Topology, LlmInvokeKind.Primary))
        {
            await sut.CompleteJsonAsync("sys", "user", cancellationToken: CancellationToken.None);
        }

        dimensionalMeasurements.Should().Be(1);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_redaction_disabled_invokes_inner_with_original_prompts()
    {
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner.Setup(c => c.CompleteJsonAsync("sys-in", "user-in", It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>())).ReturnsAsync("{}");

        LlmPromptRedactionOptions redactionOpts = new() { Enabled = false };
        Mock<IPromptRedactor> redactor = new();
        LlmCompletionAccountingClient sut = CreateClient(
            inner.Object,
            Guid.NewGuid(),
            redactionOptions: redactionOpts,
            promptRedactor: redactor.Object);

        string result = await sut.CompleteJsonAsync("sys-in", "user-in", cancellationToken: CancellationToken.None);

        result.Should().Be("{}");
        redactor.Verify(r => r.Redact(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_redaction_enabled_passes_redacted_text_to_inner()
    {
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner.Setup(c => c.CompleteJsonAsync("SYS-R", "USR-R", It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>())).ReturnsAsync("{}");

        IPromptRedactor redactor = new RecordingPromptRedactor(("sys-in", "SYS-R"), ("user-in", "USR-R"));
        LlmPromptRedactionOptions redactionOpts = new() { Enabled = true };
        LlmCompletionAccountingClient sut = CreateClient(
            inner.Object,
            Guid.NewGuid(),
            redactionOptions: redactionOpts,
            promptRedactor: redactor);

        await sut.CompleteJsonAsync("sys-in", "user-in", cancellationToken: CancellationToken.None);

        inner.Verify(c => c.CompleteJsonAsync("SYS-R", "USR-R", It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_token_usage_is_seeded_records_usage_metering_events()
    {
        Guid tenant = Guid.NewGuid();
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner
            .Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                AzureOpenAiCompletionClient.SeedLastCompletionTokenUsageForTests(7, 13);

                return Task.FromResult("{}");
            });

        Mock<IUsageMeteringService> metering = new();
        metering
            .Setup(m => m.RecordAsync(It.IsAny<UsageEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        LlmCompletionAccountingClient sut = CreateClient(inner.Object, tenant, usageMetering: metering.Object);

        await sut.CompleteJsonAsync("s", "u", cancellationToken: CancellationToken.None);

        metering.Verify(
            m => m.RecordAsync(
                It.Is<UsageEvent>(e => e.TenantId == tenant && e.Kind == UsageMeterKind.LlmPromptTokens && e.Quantity == 7),
                It.IsAny<CancellationToken>()),
            Times.Once);
        metering.Verify(
            m => m.RecordAsync(
                It.Is<UsageEvent>(
                    e => e.TenantId == tenant && e.Kind == UsageMeterKind.LlmCompletionTokens && e.Quantity == 13),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_token_usage_not_seeded_skips_usage_metering()
    {
        Guid tenant = Guid.NewGuid();
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner.Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("{}");

        Mock<IUsageMeteringService> metering = new();
        LlmCompletionAccountingClient sut = CreateClient(inner.Object, tenant, usageMetering: metering.Object);

        await sut.CompleteJsonAsync("s", "u", cancellationToken: CancellationToken.None);

        metering.Verify(
            m => m.RecordAsync(It.IsAny<UsageEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_tenant_is_empty_skips_usage_metering_even_with_seeded_tokens()
    {
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner
            .Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                AzureOpenAiCompletionClient.SeedLastCompletionTokenUsageForTests(5, 5);

                return Task.FromResult("{}");
            });

        Mock<IUsageMeteringService> metering = new();
        LlmCompletionAccountingClient sut = CreateClient(inner.Object, Guid.Empty, usageMetering: metering.Object);

        await sut.CompleteJsonAsync("s", "u", cancellationToken: CancellationToken.None);

        metering.Verify(
            m => m.RecordAsync(It.IsAny<UsageEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_token_cancelled_after_inner_returns_still_records_metering_once()
    {
        Guid tenant = Guid.NewGuid();
        using CancellationTokenSource cts = new();
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner
            .Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                AzureOpenAiCompletionClient.SeedLastCompletionTokenUsageForTests(4, 6);
                cts.Cancel();

                return Task.FromResult("{}");
            });

        Mock<IUsageMeteringService> metering = new();
        metering
            .Setup(m => m.RecordAsync(It.IsAny<UsageEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        LlmCompletionAccountingClient sut = CreateClient(inner.Object, tenant, usageMetering: metering.Object);

        await sut.CompleteJsonAsync("s", "u", cancellationToken: cts.Token);

        metering.Verify(
            m => m.RecordAsync(
                It.Is<UsageEvent>(e => e.TenantId == tenant && e.Kind == UsageMeterKind.LlmPromptTokens && e.Quantity == 4),
                CancellationToken.None),
            Times.Once);
        metering.Verify(
            m => m.RecordAsync(
                It.Is<UsageEvent>(e => e.TenantId == tenant && e.Kind == UsageMeterKind.LlmCompletionTokens && e.Quantity == 6),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_reasoning_only_usage_settles_monthly_dollar_budget()
    {
        Guid tenant = Guid.NewGuid();
        InMemoryLlmTenantBudgetRepository monthlyRepo = new();
        Mock<ILlmCostEstimator> costEstimator = new();
        costEstimator
            .Setup(e => e.EstimateUsd(0, 0, 40, It.IsAny<string?>(), It.IsAny<string?>()))
            .Returns(0.25m);

        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner
            .Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                AzureOpenAiCompletionClient.SeedLastCompletionTokenUsageForTests(0, 0, reasoningTokens: 40);

                return Task.FromResult("{}");
            });

        LlmMonthlyTenantDollarBudgetOptions monthlyOpts = new()
        {
            Enabled = true,
            IncludedUsdPerUtcMonth = 50m,
            HardCutoffUsdPerUtcMonth = 75m,
        };

        LlmCompletionAccountingClient sut = CreateClient(
            inner.Object,
            tenant,
            monthlyBudgetOptions: monthlyOpts,
            monthlyBudgetRepository: monthlyRepo,
            costEstimator: costEstimator.Object);

        await sut.CompleteJsonAsync("s", "u", cancellationToken: CancellationToken.None);

        DateTime utc = DateTime.UtcNow;
        string periodKey = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0000}-{1:00}", utc.Year, utc.Month);
        LlmTenantBudgetStateReadModel row =
            await monthlyRepo.GetOrCreateAsync(tenant, LlmBudgetPeriod.Monthly, periodKey, CancellationToken.None);

        row.CommittedUsd.Should().Be(0.25m);
        costEstimator.Verify(
            e => e.EstimateUsd(0, 0, 40, It.IsAny<string?>(), It.IsAny<string?>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task CompleteJsonAsync_when_cached_input_tokens_are_seeded_records_cached_prompt_counter()
    {
        ArchLucidInstrumentation.TestingResetProviderPromptCacheAggregates();
        _ = ArchLucidInstrumentation.LlmCachedPromptTokensTotal;
        ArchLucidInstrumentation.EnsureLlmPromptCacheObservableInstrumentsRegistered();

        long cachedTotal = 0;

        using MeterListener listener = new();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Name == "archlucid_llm_cached_prompt_tokens_total")
                meterListener.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) =>
        {
            if (instrument.Name == "archlucid_llm_cached_prompt_tokens_total")
                cachedTotal += measurement;
        });
        listener.Start();

        Guid tenant = Guid.NewGuid();
        Mock<IAgentCompletionClient> inner = new();
        inner.SetupGet(c => c.Descriptor).Returns(LlmProviderDescriptor.ForOffline("stub", "stub"));
        inner
            .Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                AzureOpenAiCompletionClient.SeedLastCompletionTokenUsageForTests(100, 12, cachedInputTokens: 60);

                return Task.FromResult("{}");
            });

        Mock<IUsageMeteringService> metering = new();
        metering
            .Setup(m => m.RecordAsync(It.IsAny<UsageEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        LlmCompletionAccountingClient sut = CreateClient(inner.Object, tenant, usageMetering: metering.Object);

        await sut.CompleteJsonAsync("s", "u", cancellationToken: CancellationToken.None);

        cachedTotal.Should().BeGreaterThanOrEqualTo(60);
    }

    private static LlmCompletionAccountingClient CreateClient(
        IAgentCompletionClient inner,
        Guid tenantId,
        LlmTokenQuotaWindowTracker? quotaTracker = null,
        LlmTokenQuotaOptions? clientQuotaOptions = null,
        LlmPromptRedactionOptions? redactionOptions = null,
        IPromptRedactor? promptRedactor = null,
        IUsageMeteringService? usageMetering = null,
        LlmDailyTenantTokenWindowOptions? dailyBudgetOptions = null,
        ILlmTenantBudgetRepository? dailyBudgetRepository = null,
        LlmMonthlyTenantDollarBudgetOptions? monthlyBudgetOptions = null,
        ILlmTenantBudgetRepository? monthlyBudgetRepository = null,
        ILlmCostEstimator? costEstimator = null,
        bool usesCustomerCredential = false)
    {
        LlmTokenQuotaOptions quotaOptsBinding =
            clientQuotaOptions ?? new LlmTokenQuotaOptions { Enabled = false };

        LlmTokenQuotaWindowTracker tracker = quotaTracker ?? new LlmTokenQuotaWindowTracker(
            new FixedValueOptionsMonitor<LlmTokenQuotaOptions>(quotaOptsBinding));

        Mock<IScopeContextProvider> scope = new();
        scope.Setup(p => p.GetCurrentScope()).Returns(
            new ScopeContext { TenantId = tenantId, WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() });

        LlmPromptRedactionOptions redaction = redactionOptions ?? new LlmPromptRedactionOptions { Enabled = false };
        IPromptRedactor redactor = promptRedactor ?? new NoOpPromptRedactor();

        Mock<IUsageMeteringService> metering = usageMetering is not null
            ? Mock.Get(usageMetering)
            : new Mock<IUsageMeteringService>();

        metering.Setup(m => m.RecordAsync(It.IsAny<UsageEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ILlmCostEstimator costEstimatorBinding;

        if (costEstimator is not null)
        {
            costEstimatorBinding = costEstimator;
        }
        else
        {
            Mock<ILlmCostEstimator> costEstimatorMock = new();
            costEstimatorMock
                .Setup(e => e.EstimateUsd(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>()))
                .Returns(0m);
            costEstimatorBinding = costEstimatorMock.Object;
        }

        LlmDailyTenantTokenWindowOptions dailyOptsBinding =
            dailyBudgetOptions ?? new LlmDailyTenantTokenWindowOptions { Enabled = false };
        ILlmTenantBudgetRepository dailyRepoBinding =
            dailyBudgetRepository ?? new InMemoryLlmTenantBudgetRepository();
        LlmDailyTenantBudgetTracker dailyTracker = new(
            new FixedValueOptionsMonitor<LlmDailyTenantTokenWindowOptions>(dailyOptsBinding),
            dailyRepoBinding);

        LlmMonthlyTenantDollarBudgetOptions monthlyOptsBinding =
            monthlyBudgetOptions ?? new LlmMonthlyTenantDollarBudgetOptions { Enabled = false };
        ILlmTenantBudgetRepository monthlyRepoBinding =
            monthlyBudgetRepository ?? new InMemoryLlmTenantBudgetRepository();
        LlmMonthlyTenantDollarBudgetTracker monthlyTracker = new(
            new FixedValueOptionsMonitor<LlmMonthlyTenantDollarBudgetOptions>(monthlyOptsBinding),
            costEstimatorBinding,
            monthlyRepoBinding,
            new InMemoryLlmMonthlyTenantBudgetReservationStore(monthlyRepoBinding, TimeProvider.System),
            new NoOpLlmTenantWalletService(),
            new PassthroughTenantLlmMonthlyBudgetCapResolver(),
            new ConfigurationBuilder().Build(),
            CreateNonProductionHostEnvironment(),
            TimeProvider.System);

        Mock<IAuditService> audit = new();
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        LlmCompletionAccountingTelemetry accountingTelemetry = new(
            new FixedValueOptionsMonitor<LlmTelemetryOptions>(new LlmTelemetryOptions()),
            new FixedValueOptionsMonitor<LlmTelemetryLabelOptions>(new LlmTelemetryLabelOptions()),
            metering.Object,
            costEstimatorBinding,
            new FixedValueOptionsMonitor<LlmMonthlyTenantDollarBudgetOptions>(monthlyOptsBinding),
            NullLogger<LlmCompletionAccountingTelemetry>.Instance);

        return new LlmCompletionAccountingClient(
            inner,
            tracker,
            scope.Object,
            new FixedValueOptionsMonitor<LlmTokenQuotaOptions>(quotaOptsBinding),
            accountingTelemetry,
            new FixedValueOptionsMonitor<LlmPromptRedactionOptions>(redaction),
            redactor,
            new FixedValueOptionsMonitor<LlmDailyTenantTokenWindowOptions>(dailyOptsBinding),
            dailyTracker,
            new FixedValueOptionsMonitor<LlmMonthlyTenantDollarBudgetOptions>(monthlyOptsBinding),
            monthlyTracker,
            costEstimatorBinding,
            new NoOpAiBudgetPreCallGuard(),
            new NoOpDemoAiPromptCache(),
            new FixedValueOptionsMonitor<AiUsageControlsOptions>(new AiUsageControlsOptions()),
            audit.Object,
            usesCustomerCredential: usesCustomerCredential);
    }

    /// <summary>Maps inputs to fixed redacted outputs for deterministic assertions.</summary>
    private sealed class RecordingPromptRedactor(params (string In, string Out)[] map) : IPromptRedactor
    {
        private readonly Dictionary<string, string> _map = map.ToDictionary(x => x.In, x => x.Out, StringComparer.Ordinal);

        public PromptRedactionOutcome Redact(string? input)
        {
            string key = input ?? string.Empty;

            if (!_map.TryGetValue(key, out string? text))
                throw new InvalidOperationException($"Unexpected redaction input: {key}");

            return new PromptRedactionOutcome(text, ImmutableDictionary<string, int>.Empty);
        }

        public PromptRedactionOutcome RedactAlways(string? input) => Redact(input);
    }

    private static IHostEnvironment CreateNonProductionHostEnvironment() => new NonProductionTestHostEnvironment();
}
