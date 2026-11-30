using ArchLucid.Core.Resilience;
using ArchLucid.Host.Composition.AzureOpenAI;
using ArchLucid.Host.Composition.Startup.Modules.Agents;
using ArchLucid.Host.Core.Resilience;

using FluentAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ArchLucid.Host.Composition.Tests;

[Trait("Category", "Unit")]
public sealed class TenantAzureOpenAiCircuitRegistryTests
{
    [Fact]
    public void Customer_circuits_share_policy_not_state_and_recover_independently()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureOpenAI:CircuitBreaker:Completion:FailureThreshold"] = "1",
                ["AzureOpenAI:CircuitBreaker:DurationOfBreakSeconds"] = "30",
            })
            .Build();
        ServiceCollection services = new();
        AzureOpenAiCircuitBreakerCompositionModule.Register(services, configuration);

        using ServiceProvider sp = services.BuildServiceProvider();
        IOptionsMonitor<CircuitBreakerOptions> options = sp.GetRequiredService<IOptionsMonitor<CircuitBreakerOptions>>();
        FakeTimeProvider clock = new();
        TenantAzureOpenAiCircuitRegistry registry = new(options, clock);
        CircuitBreakerGate managed = new(OpenAiCircuitBreakerKeys.Completion, options, clock);
        Guid firstTenant = Guid.NewGuid();
        Guid secondTenant = Guid.NewGuid();
        CircuitBreakerGate first = registry.Get(firstTenant);
        CircuitBreakerGate second = registry.Get(secondTenant);

        first.Admit().RecordFailure();
        Action rejected = () => registry.Get(firstTenant).Admit();
        rejected.Should().Throw<CircuitBreakerOpenException>();
        second.Admit().RecordSuccess();
        managed.Admit().RecordSuccess();
        registry.Get(firstTenant).Should().BeSameAs(first);
        first.GateName.Should().Be(second.GateName);

        clock.Advance(TimeSpan.FromSeconds(30));
        CircuitBreakerGate.CallAdmission probe = first.Admit();
        probe.IsHalfOpenProbe.Should().BeTrue();
        probe.RecordSuccess();
        first.CurrentState.Should().Be("Closed");

        managed.Admit().RecordFailure();
        first.Admit().RecordSuccess();
        second.Admit().RecordSuccess();
    }
}
