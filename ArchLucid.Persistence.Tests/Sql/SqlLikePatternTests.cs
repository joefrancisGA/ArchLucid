using ArchLucid.Persistence.Sql;

namespace ArchLucid.Persistence.Tests.Sql;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class SqlLikePatternTests
{
    [Theory]
    [InlineData("gateway", "gateway")]
    [InlineData("sa_1", "sa\\_1")]
    [InlineData("100%", "100\\%")]
    [InlineData("a\\b", "a\\\\b")]
    [InlineData("rg_[prod]", "rg\\_[[]prod]")]
    public void Escape_treats_like_wildcards_as_literals(string input, string expected)
    {
        SqlLikePattern.Escape(input).Should().Be(expected);
    }

    [Fact]
    public void Escape_rejects_null()
    {
        Action act = () => SqlLikePattern.Escape(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }
}
