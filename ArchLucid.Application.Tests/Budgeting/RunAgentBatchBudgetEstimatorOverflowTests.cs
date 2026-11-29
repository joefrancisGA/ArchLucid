using ArchLucid.Application.Budgeting;

namespace ArchLucid.Application.Tests.Budgeting;

[Trait("Category", "Unit")]
public sealed class RunAgentBatchBudgetEstimatorOverflowTests
{
    [Fact]
    public void Usd_estimate_does_not_overflow_before_decimal_multiplication()
    {
        Assert.Equal(25_000_000m, RunAgentBatchBudgetEstimator.EstimateBatchUsd(50_000, 50_000, 0.01m));
    }

    [Fact]
    public void Token_estimate_overflow_saturates_so_the_run_cap_still_rejects_it()
    {
        Assert.Equal(long.MaxValue, RunAgentBatchBudgetEstimator.EstimateBatchTokens(int.MaxValue, int.MaxValue, 3, 0));
    }

    [Fact]
    public void Token_estimate_preserves_zero_and_representable_totals()
    {
        Assert.Equal(0L, RunAgentBatchBudgetEstimator.EstimateBatchTokens(int.MaxValue, int.MaxValue, -1, 0));
        Assert.Equal(9_223_372_028_264_841_218L, RunAgentBatchBudgetEstimator.EstimateBatchTokens(int.MaxValue, int.MaxValue, 1, 1));
        Assert.Equal(36L, RunAgentBatchBudgetEstimator.EstimateBatchTokens(3, 2, 1, 5));
    }
}
