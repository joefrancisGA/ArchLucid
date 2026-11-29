using ArchLucid.Application.Integrations.Itsm;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Integrations.Itsm;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantItsmOutboundSettingsUpsertValidationTests
{
    [Fact]
    public void TryValidateJiraProjectKeyOverride_accepts_null_and_alphanumeric()
    {
        TenantItsmOutboundSettingsUpsertValidation.TryValidateJiraProjectKeyOverride(null, out string? trimmed, out string? error)
            .Should().BeTrue();
        trimmed.Should().BeNull();
        error.Should().BeNull();

        TenantItsmOutboundSettingsUpsertValidation.TryValidateJiraProjectKeyOverride("ARCH-1", out trimmed, out error)
            .Should().BeTrue();
        trimmed.Should().Be("ARCH-1");
    }

    [Fact]
    public void TryValidateJiraProjectKeyOverride_rejects_invalid_characters()
    {
        TenantItsmOutboundSettingsUpsertValidation.TryValidateJiraProjectKeyOverride("bad key", out _, out string? error)
            .Should().BeFalse();
        error.Should().Contain("letters");
    }

    [Fact]
    public void TryValidateJiraIssueTypeBySeverityJson_requires_object()
    {
        TenantItsmOutboundSettingsUpsertValidation.TryValidateJiraIssueTypeBySeverityJson("[]", out _, out string? error)
            .Should().BeFalse();
        error.Should().Contain("JSON object");
    }

    [Theory]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void TryValidateJiraIssueTypeBySeverityJson_rejects_unusable_values(string invalidValue)
    {
        string json = $"{{\"Critical\":\"Bug\",\"Warning\":{invalidValue}}}";

        TenantItsmOutboundSettingsUpsertValidation.TryValidateJiraIssueTypeBySeverityJson(json, out _, out string? error)
            .Should().BeFalse();
        error.Should().Contain("string or null");
    }

    [Fact]
    public void TryValidateJiraIssueTypeBySeverityJson_retains_optional_legacy_values()
    {
        const string json = "{\"Critical\":\"Bug\",\"Warning\":null,\"Info\":\" \"}";

        TenantItsmOutboundSettingsUpsertValidation.TryValidateJiraIssueTypeBySeverityJson($"  {json}  ", out string? trimmed, out string? error)
            .Should().BeTrue();
        trimmed.Should().Be(json);
        error.Should().BeNull();
    }

    [Fact]
    public void TryValidateJiraIssueTypeBySeverityJson_accepts_valid_object()
    {
        TenantItsmOutboundSettingsUpsertValidation.TryValidateJiraIssueTypeBySeverityJson(
                "{\"Critical\":\"Bug\"}",
                out string? trimmed,
                out string? error)
            .Should().BeTrue();
        trimmed.Should().Contain("Critical");
        error.Should().BeNull();
    }
}
