using ArchLucid.Application.Runs;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
public sealed class AuthorityRunIdentifierTests
{
    [Fact]
    public void TryParse_accepts_padded_n_format_run_id()
    {
        const string runId = " abc123def4567890abc123def4567890 ";

        bool parsed = AuthorityRunIdentifier.TryParse(runId, out Guid runGuid);

        parsed.Should().BeTrue();
        runGuid.ToString("N").Should().Be("abc123def4567890abc123def4567890");
    }
}