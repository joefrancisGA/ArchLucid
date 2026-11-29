using ArchLucid.Application.Integrations.AzureBoards;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Integrations.AzureBoards;

[Trait("Category", "Unit")]
public sealed class AzureBoardsLastConnectionTestInterpreterTests
{
    [Fact]
    public void TryInterpret_returns_null_when_no_last_test_exists()
    {
        AzureBoardsLastConnectionTestInterpreter.TryInterpret(null, null).Should().BeNull();
        AzureBoardsLastConnectionTestInterpreter.TryInterpret(null, "   ").Should().BeNull();
    }

    [Theory]
    [InlineData("Azure Boards reachable (2 project(s) discovered).")]
    [InlineData("Connection check succeeded.")]
    [InlineData("  AZURE BOARDS REACHABLE (0 project(s) discovered).  ")]
    [InlineData("Azure Boards reachable.")]
    [InlineData("Connection check succeeded")]
    public void TryInterpret_returns_true_for_success_summaries(string summary)
    {
        AzureBoardsLastConnectionTestInterpreter.TryInterpret(DateTime.UtcNow, summary).Should().BeTrue();
        AzureBoardsLastConnectionTestInterpreter.IsSuccessSummary(summary).Should().BeTrue();
    }

    [Theory]
    [InlineData("Azure Boards connection test failed.")]
    [InlineData("Azure Boards is not reachable.")]
    [InlineData("Azure Boards is unreachable.")]
    [InlineData("The connection did not succeed.")]
    [InlineData("Azure Boards reachable (2 project(s) discovered). The connection test failed.")]
    public void TryInterpret_returns_false_for_failed_summaries(string summary)
    {
        AzureBoardsLastConnectionTestInterpreter.TryInterpret(DateTime.UtcNow, summary).Should().BeFalse();
        AzureBoardsLastConnectionTestInterpreter.IsSuccessSummary(summary).Should().BeFalse();
    }

    [Fact]
    public void IsSuccessSummary_returns_false_for_blank()
    {
        AzureBoardsLastConnectionTestInterpreter.IsSuccessSummary(null).Should().BeFalse();
        AzureBoardsLastConnectionTestInterpreter.IsSuccessSummary("  ").Should().BeFalse();
    }
}
