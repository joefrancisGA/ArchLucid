using ArchLucid.Core.Configuration;
using ArchLucid.Host.Core.Hosted;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Core.Tests.Hosted;

[Trait("Category", "Unit")]
public sealed class SqlConnectionPoolWarmupHostedServiceTests
{
    [Fact]
    public async Task Invalid_pool_override_is_logged_without_failing_startup()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ArchLucid"] = "Server=localhost;Database=Warmup;Integrated Security=true",
            })
            .Build();
        Mock<IOptionsMonitor<SqlConnectionPoolWarmupOptions>> warmup = new();
        warmup.SetupGet(o => o.CurrentValue).Returns(new SqlConnectionPoolWarmupOptions { Enabled = true });
        Mock<IOptionsMonitor<SqlConnectionPoolOptions>> pool = new();
        pool.SetupGet(o => o.CurrentValue).Returns(new SqlConnectionPoolOptions { MaxPoolSize = 0 });
        Mock<ILogger<SqlConnectionPoolWarmupHostedService>> logger = new();
        logger.Setup(l => l.IsEnabled(LogLevel.Warning)).Returns(true);

        SqlConnectionPoolWarmupHostedService service = new(configuration, warmup.Object, pool.Object, logger.Object);

        await service.StartAsync(CancellationToken.None);

        logger.Verify(l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("continuing fail-open", StringComparison.Ordinal)),
                It.Is<Exception?>(error => error is InvalidOperationException),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
