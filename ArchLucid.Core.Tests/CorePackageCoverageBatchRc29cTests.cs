using ArchLucid.Contracts.Alerts.Composite;
using ArchLucid.Core.Alerts;
using ArchLucid.Core.Alerts.Composite;
using ArchLucid.Core.Identity;

using FluentAssertions;

namespace ArchLucid.Core.Tests;

/// <summary>RC29c package-coverage batch: identity issuer normalization and composite alert dedupe keys.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CorePackageCoverageBatchRc29cTests
{
    [Theory]
    [InlineData("https://accounts.google.com/", "https://accounts.google.com")]
    [InlineData("  HTTPS://LOGIN.MICROSOFTONLINE.COM/tenant/v2.0/ ", "https://login.microsoftonline.com/tenant/v2.0")]
    public void IdentityIssuerNormalizer_Normalize_trims_and_lowercases(string issuer, string expected)
    {
        IdentityIssuerNormalizer.Normalize(issuer).Should().Be(expected);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("///")]
    [InlineData("  ///  ")]
    public void IdentityIssuerNormalizer_Normalize_rejects_slash_only_issuers(string issuer)
    {
        Action act = () => IdentityIssuerNormalizer.Normalize(issuer);

        act.Should().Throw<ArgumentException>().WithParameterName("issuer");
    }

    [Fact]
    public void IdentityIssuerNormalizer_Normalize_preserves_nonempty_issuer_without_trailing_slashes()
    {
        IdentityIssuerNormalizer.Normalize("  ARCHLUCID:TRIAL-LOCAL///  ")
            .Should().Be("archlucid:trial-local");
    }

    [Fact]
    public void IdentityIssuerNormalizer_NormalizeMicrosoftEntraIssuer_builds_v2_issuer_url()
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        string issuer = IdentityIssuerNormalizer.NormalizeMicrosoftEntraIssuer(tenantId);

        issuer.Should().Be($"https://login.microsoftonline.com/{tenantId:D}/v2.0");
    }

    [Fact]
    public void IdentityIssuerConstants_exposes_canonical_issuer_tokens()
    {
        IdentityIssuerConstants.TrialLocalPassword.Should().Be("archlucid:trial-local");
        IdentityIssuerConstants.EmailOneTimeCode.Should().Be("archlucid:email-otp");
        IdentityIssuerConstants.GoogleAccountsIssuer.Should().Contain("google.com");
        IdentityIssuerConstants.MicrosoftLoginOnlinePrefix.Should().Contain("microsoftonline.com");
        IdentityIssuerConstants.MicrosoftLoginOnlineSuffix.Should().Be("/v2.0");
    }

    [Fact]
    public void CompositeAlertDeduplicationKeyBuilder_builds_scope_specific_keys()
    {
        Guid compositeRuleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid runId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Guid comparedRunId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        AlertEvaluationContext context = new()
        {
            RunId = runId,
            ComparedToRunId = comparedRunId,
        };

        CompositeAlertDeduplicationKeyBuilder.Build(
            new CompositeAlertRule { CompositeRuleId = compositeRuleId, DedupeScope = CompositeDedupeScope.RuleOnly },
            context)
            .Should()
            .Be($"composite:{compositeRuleId:D}");

        CompositeAlertDeduplicationKeyBuilder.Build(
            new CompositeAlertRule { CompositeRuleId = compositeRuleId, DedupeScope = CompositeDedupeScope.RuleAndRun },
            context)
            .Should()
            .Be($"composite:{compositeRuleId:D}:run:{runId:D}");

        CompositeAlertDeduplicationKeyBuilder.Build(
            new CompositeAlertRule
            {
                CompositeRuleId = compositeRuleId,
                DedupeScope = CompositeDedupeScope.RuleAndComparison,
            },
            context)
            .Should()
            .Be($"composite:{compositeRuleId:D}:run:{runId:D}:compare:{comparedRunId:D}");
    }

    [Fact]
    public void CompositeAlertDeduplicationKeyBuilder_throws_when_arguments_null()
    {
        CompositeAlertRule rule = new();
        AlertEvaluationContext context = new();

        FluentActions
            .Invoking(() => CompositeAlertDeduplicationKeyBuilder.Build(null!, context))
            .Should()
            .Throw<ArgumentNullException>();

        FluentActions
            .Invoking(() => CompositeAlertDeduplicationKeyBuilder.Build(rule, null!))
            .Should()
            .Throw<ArgumentNullException>();
    }

    [Fact]
    public void Composite_alert_comparison_key_keeps_current_run_and_baseline_in_order()
    {
        Guid ruleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid baselineId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Guid currentId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        CompositeAlertRule rule = new()
        {
            CompositeRuleId = ruleId,
            DedupeScope = CompositeDedupeScope.RuleAndComparison,
        };

        string key = CompositeAlertDeduplicationKeyBuilder.Build(
            rule, new AlertEvaluationContext { RunId = currentId, ComparedToRunId = baselineId });
        string reverseKey = CompositeAlertDeduplicationKeyBuilder.Build(
            rule, new AlertEvaluationContext { RunId = baselineId, ComparedToRunId = currentId });

        key.Should().Be($"composite:{ruleId:D}:run:{currentId:D}:compare:{baselineId:D}");
        reverseKey.Should().Be($"composite:{ruleId:D}:run:{baselineId:D}:compare:{currentId:D}");
    }
}
