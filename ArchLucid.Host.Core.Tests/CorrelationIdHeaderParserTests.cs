using ArchLucid.Host.Core.Middleware;

using FluentAssertions;

using Microsoft.AspNetCore.Http;

namespace ArchLucid.Host.Core.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class CorrelationIdHeaderParserTests
{
    [Theory]
    [InlineData("  abc-123.XY_  ", "abc-123.XY_")]
    [InlineData("abc 123", null)]
    [InlineData("   ", null)]
    public void TryParse_uses_the_same_canonical_token_as_the_header_path(string raw, string? expected)
    {
        HeaderDictionary headers = new() { [CorrelationIdHeaderParser.HeaderName] = raw };

        CorrelationIdHeaderParser.TryParse(raw, out string? outbound).Should().Be(expected is not null);
        CorrelationIdHeaderParser.TryGetValidIncomingCorrelationId(headers, out string? inbound)
            .Should().Be(expected is not null);
        outbound.Should().Be(expected);
        inbound.Should().Be(expected);
    }

    [Fact]
    public void TryGetValidIncomingCorrelationId_returns_false_when_header_absent()
    {
        HeaderDictionary headers = new();

        bool ok = CorrelationIdHeaderParser.TryGetValidIncomingCorrelationId(headers, out string? id);

        ok.Should().BeFalse();
        id.Should().BeNull();
    }

    [Fact]
    public void TryGetValidIncomingCorrelationId_accepts_trimmed_safe_token()
    {
        HeaderDictionary headers = new();
        headers[CorrelationIdHeaderParser.HeaderName] = "  abc-123.XY_  ";

        bool ok = CorrelationIdHeaderParser.TryGetValidIncomingCorrelationId(headers, out string? id);

        ok.Should().BeTrue();
        id.Should().Be("abc-123.XY_");
    }

    [Theory]
    [InlineData("safe-one", "safe-two")]
    [InlineData("safe-one", "unsafe;other")]
    public void TryGetValidIncomingCorrelationId_rejects_duplicate_header_values(
        string first, string second)
    {
        HeaderDictionary headers = new();
        headers[CorrelationIdHeaderParser.HeaderName] =
            new Microsoft.Extensions.Primitives.StringValues(new[] { first, second });

        bool ok = CorrelationIdHeaderParser.TryGetValidIncomingCorrelationId(headers, out string? id);

        ok.Should().BeFalse();
        id.Should().BeNull();
    }

    [Fact]
    public void TryGetValidIncomingCorrelationId_rejects_unsafe_characters()
    {
        HeaderDictionary headers = new();
        headers[CorrelationIdHeaderParser.HeaderName] = "bad;drop";

        bool ok = CorrelationIdHeaderParser.TryGetValidIncomingCorrelationId(headers, out string? id);

        ok.Should().BeFalse();
        id.Should().BeNull();
    }

    [Fact]
    public void TryGetValidIncomingCorrelationId_rejects_overlong_value()
    {
        HeaderDictionary headers = new();
        headers[CorrelationIdHeaderParser.HeaderName] = new string('a', 65);

        bool ok = CorrelationIdHeaderParser.TryGetValidIncomingCorrelationId(headers, out string? id);

        ok.Should().BeFalse();
        id.Should().BeNull();
    }
}
