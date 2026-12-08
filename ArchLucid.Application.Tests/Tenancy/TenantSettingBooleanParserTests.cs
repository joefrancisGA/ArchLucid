using ArchLucid.Application.Tenancy;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Tenancy;

[Trait("Category", "Unit")]
public sealed class TenantSettingBooleanParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParse_returns_false_for_missing_values(string? raw)
    {
        bool parsed = TenantSettingBooleanParser.TryParse(raw, out bool value);

        parsed.Should().BeFalse();
        value.Should().BeFalse();
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("False", false)]
    [InlineData("  true  ", true)]
    public void TryParse_parses_bool_strings(string raw, bool expected)
    {
        bool parsed = TenantSettingBooleanParser.TryParse(raw, out bool value);

        parsed.Should().BeTrue();
        value.Should().Be(expected);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("yes")]
    [InlineData("not-a-bool")]
    public void TryParse_rejects_non_bool_tokens(string raw)
    {
        bool parsed = TenantSettingBooleanParser.TryParse(raw, out bool value);

        parsed.Should().BeFalse();
        value.Should().BeFalse();
    }

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public void Format_writes_lowercase_bool_strings(bool value, string expected)
    {
        TenantSettingBooleanParser.Format(value).Should().Be(expected);
    }
}