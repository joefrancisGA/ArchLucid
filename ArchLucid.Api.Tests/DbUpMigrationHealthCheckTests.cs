using ArchLucid.Api.Health;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Health;
using ArchLucid.Persistence.Connections;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Api.Tests;

[Trait("Suite", "Api")]
[Trait("Category", "Unit")]
public sealed class DbUpMigrationHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_in_memory_storage_skips_sql_probe()
    {
        Mock<ISqlConnectionFactory> connectionFactory = new();
        DbUpMigrationHealthCheck check = new(
            Options.Create(new ArchLucidOptions { StorageProvider = "InMemory" }),
            connectionFactory.Object);

        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Healthy);
        result.Description.Should().Contain("InMemory");
        connectionFactory.Verify(
            factory => factory.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CheckHealthAsync_when_sql_probe_fails_returns_unhealthy()
    {
        Mock<ISqlConnectionFactory> connectionFactory = new();
        connectionFactory
            .Setup(factory => factory.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("connection failed"));

        DbUpMigrationHealthCheck check = new(
            Options.Create(new ArchLucidOptions { StorageProvider = "Sql" }),
            connectionFactory.Object);

        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("probe failed");
    }

    [Fact]
    public async Task CheckHealthAsync_sql_storage_without_connection_factory_returns_unhealthy()
    {
        DbUpMigrationHealthCheck check = new(
            Options.Create(new ArchLucidOptions { StorageProvider = "Sql" }));

        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Contain("not registered");
    }

    [Fact]
    public async Task Health_check_service_skips_dbup_probe_when_in_memory_and_sql_factory_is_absent()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddOptions();
        services.Configure<ArchLucidOptions>(options => options.StorageProvider = "InMemory");
        services.AddHealthChecks()
            .AddCheck<DbUpMigrationHealthCheck>(
                "dbup_migrations",
                failureStatus: HealthStatus.Unhealthy,
                tags: [ReadinessTags.Ready]);

        await using ServiceProvider provider = services.BuildServiceProvider();
        HealthCheckService healthChecks = provider.GetRequiredService<HealthCheckService>();

        HealthReport report = await healthChecks.CheckHealthAsync(
            static registration => registration.Tags.Contains(ReadinessTags.Ready),
            CancellationToken.None);

        report.Status.Should().Be(HealthStatus.Healthy);
        report.Entries["dbup_migrations"].Description.Should().Contain("InMemory");
    }

    [Fact]
    public async Task Health_check_service_uses_registered_sql_factory()
    {
        Mock<ISqlConnectionFactory> connectionFactory = new();
        connectionFactory
            .Setup(factory => factory.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("connection failed"));

        ServiceCollection services = new();
        services.AddLogging();
        services.AddOptions();
        services.Configure<ArchLucidOptions>(options => options.StorageProvider = "Sql");
        services.AddSingleton(connectionFactory.Object);
        services.AddHealthChecks()
            .AddCheck<DbUpMigrationHealthCheck>(
                "dbup_migrations",
                failureStatus: HealthStatus.Unhealthy,
                tags: [ReadinessTags.Ready]);

        await using ServiceProvider provider = services.BuildServiceProvider();
        HealthCheckService healthChecks = provider.GetRequiredService<HealthCheckService>();

        HealthReport report = await healthChecks.CheckHealthAsync(CancellationToken.None);

        report.Entries["dbup_migrations"].Status.Should().Be(HealthStatus.Unhealthy);
        report.Entries["dbup_migrations"].Description.Should().Contain("probe failed");
        connectionFactory.Verify(
            factory => factory.CreateOpenConnectionAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
