using ArchLucid.Core.Support;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Support;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SupportBundleLogDiagnosticsAnalyzerTests
{
    [Fact]
    public void Analyze_detects_timeout_unauthorized_rate_limit_and_server_errors()
    {
        const string log = """
                           request failed with timeout after 30s
                           HTTP 401 Unauthorized from identity
                           received 429 Too Many Requests
                           upstream returned 503 Service Unavailable
                           """;

        IReadOnlyList<SupportBundleLogDiagnosticFinding> findings = SupportBundleLogDiagnosticsAnalyzer.Analyze(log);

        findings.Select(static f => f.Title).Should().Contain([
            "Timeouts or deadline exceeded",
            "Authentication failures (401 / Unauthorized)",
            "Rate limiting (429 / throttling)",
            "Upstream or API server errors (5xx)",
        ]);
    }

    [Theory]
    [InlineData("The dependency throttled requests after a burst.")]
    [InlineData("The dependency is throttling requests.")]
    [InlineData("Requests were rate-limited by the dependency.")]
    [InlineData("The dependency hit its rate limits.")]
    public void Analyze_detects_textual_rate_limiting_without_http_status(string log)
    {
        var finding = Assert.Single(SupportBundleLogDiagnosticsAnalyzer.Analyze(log));
        Assert.Equal("Rate limiting (429 / throttling)", finding.Title);
        Assert.Equal(1, finding.OccurrenceCount);
    }

    [Fact]
    public void Analyze_does_not_match_the_throttle_stem_inside_an_unrelated_word()
    {
        SupportBundleLogDiagnosticsAnalyzer.Analyze("Using an unthrottled test fixture.").Should().BeEmpty();
    }

    [Fact]
    public void Analyze_counts_all_matches_in_one_diagnostic_category()
    {
        const string log = "Request timed out.\nAnother request reported timeout.\nCompleted normally.";

        var finding = Assert.Single(SupportBundleLogDiagnosticsAnalyzer.Analyze(log));

        Assert.Equal("Timeouts or deadline exceeded", finding.Title);
        Assert.Equal(2, finding.OccurrenceCount);
    }

    [Fact]
    public void BuildSummary_with_no_log_text_lists_none_detected()
    {
        string summary = SupportBundleLogDiagnosticsAnalyzer.BuildSummary(null, DateTimeOffset.Parse("2026-05-21T12:00:00Z"));

        summary.Should().Contain("No log excerpt was available");
        summary.Should().Contain("(none detected");
    }
}
