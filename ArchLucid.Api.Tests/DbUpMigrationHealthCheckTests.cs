using ArchLucid.Api.Health;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Health;
using ArchLucid.Persistence.Connections;

using FluentAssertions;

using Microsoft.Data.SqlClient;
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
    public async Task CheckHealthAsync_precanceled_token_does_not_open_sql_connection()
    {
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();
        Mock<ISqlConnectionFactory> connectionFactory = new(MockBehavior.Strict);
        DbUpMigrationHealthCheck check = new(
            Options.Create(new ArchLucidOptions { StorageProvider = "Sql" }),
            connectionFactory.Object);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            check.CheckHealthAsync(new HealthCheckContext(), cancellation.Token));

        Assert.Equal(cancellation.Token, error.CancellationToken);
        connectionFactory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CheckHealthAsync_does_not_query_when_connection_arrives_after_cancellation()
    {
        using CancellationTokenSource cancellation = new();
        Mock<ISqlConnectionFactory> connectionFactory = new(MockBehavior.Strict);
        // An unopened connection can never satisfy the probe: cancellation must win before reading its journal.
        connectionFactory.Setup(factory => factory.CreateOpenConnectionAsync(cancellation.Token))
            .ReturnsAsync(() =>
            {
                cancellation.Cancel();
                return new SqlConnection();
            });
        DbUpMigrationHealthCheck check = new(
            Options.Create(new ArchLucidOptions { StorageProvider = "Sql" }),
            connectionFactory.Object);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            check.CheckHealthAsync(new HealthCheckContext(), cancellation.Token));

        Assert.Equal(cancellation.Token, error.CancellationToken);
        connectionFactory.Verify(factory => factory.CreateOpenConnectionAsync(cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task CheckHealthAsync_provider_cancellation_without_request_cancellation_is_unhealthy()
    {
        Mock<ISqlConnectionFactory> connectionFactory = new(MockBehavior.Strict);
        OperationCanceledException providerError = new("Provider operation canceled independently.");
        connectionFactory.Setup(factory => factory.CreateOpenConnectionAsync(CancellationToken.None))
            .ThrowsAsync(providerError);
        DbUpMigrationHealthCheck check = new(
            Options.Create(new ArchLucidOptions { StorageProvider = "Sql" }),
            connectionFactory.Object);

        HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Same(providerError, result.Exception);
    }

    [Fact]
    public async Task Health_check_service_propagates_canceled_sql_probe()
    {
        using CancellationTokenSource cancellation = new();
        Mock<ISqlConnectionFactory> connectionFactory = new(MockBehavior.Strict);
        connectionFactory.Setup(factory => factory.CreateOpenConnectionAsync(cancellation.Token))
            .Returns(() =>
            {
                cancellation.Cancel();
                return Task.FromCanceled<SqlConnection>(cancellation.Token);
            });
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<ArchLucidOptions>(options => options.StorageProvider = "Sql");
        services.AddSingleton(connectionFactory.Object);
        services.AddHealthChecks()
            .AddCheck<DbUpMigrationHealthCheck>("dbup_migrations", tags: [ReadinessTags.Ready]);
        await using ServiceProvider provider = services.BuildServiceProvider();
        HealthCheckService healthChecks = provider.GetRequiredService<HealthCheckService>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            healthChecks.CheckHealthAsync(cancellation.Token));

        connectionFactory.Verify(factory => factory.CreateOpenConnectionAsync(cancellation.Token), Times.Once);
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
