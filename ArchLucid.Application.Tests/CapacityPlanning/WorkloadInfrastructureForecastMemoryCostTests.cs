using ArchLucid.Application.CapacityPlanning;

namespace ArchLucid.Application.Tests.CapacityPlanning;

[Trait("Category", "Unit")]
public sealed class WorkloadInfrastructureForecastMemoryCostTests
{
    [Fact]
    public void Priced_memory_uses_each_workloads_duration_and_memory()
    {
        WorkloadInfrastructureForecast.Result result = WorkloadInfrastructureForecast.Estimate(
            [
                new(WorkloadInfrastructureForecast.WorkloadKind.DocumentIngestion, 3, 0m, 5m, 2m, 0m, 0m),
                new(WorkloadInfrastructureForecast.WorkloadKind.GraphAnalysis, 2, 0m, 4m, 8m, 0m, 0m),
                new(WorkloadInfrastructureForecast.WorkloadKind.BackgroundJob, 0, 0m, 10m, 100m, 0m, 0m),
            ],
            new(1m, 8m, 0.5m, 1m, 4),
            new(0m, 0.5m, 0m, 0m, 0m, 0m));

        Assert.Equal(47m, result.CostUsd); // (3 × 5 × 2 + 2 × 4 × 8) × 0.5
        Assert.Equal(23m, result.WorkerSeconds);
        Assert.True(result.Feasible);
    }
}
