using ArchLucid.Persistence.Telemetry;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Telemetry;

[Trait("Category", "Unit")]
public sealed class NoopFirstTenantFunnelEventStoreTests
{
    [Fact]
    public async Task AppendAsync_completes_without_side_effects()
    {
        NoopFirstTenantFunnelEventStore sut = new();

        Func<Task> act = () => sut.AppendAsync(
            "tenant.created",
            Guid.NewGuid(),
            DateTime.UtcNow,
            CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task AppendAsync_returns_completed_task_without_mutation_semantics()
    {
        NoopFirstTenantFunnelEventStore sut = new();
        Guid tenantId = Guid.NewGuid();

        Task first = sut.AppendAsync("tenant.created", tenantId, DateTime.UtcNow, CancellationToken.None);
        Task second = sut.AppendAsync("tenant.activated", tenantId, DateTime.UtcNow.AddMinutes(1), CancellationToken.None);

        await Task.WhenAll(first, second);

        first.IsCompletedSuccessfully.Should().BeTrue();
        second.IsCompletedSuccessfully.Should().BeTrue();
    }
}
