using System.Text.RegularExpressions;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

/// <summary>
/// FND-111 4c boundary: engineering HistoricalRevalidation paths remain offline preview only until owner notification infra ships.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd111NoLiveCustomerNoticeDeliveryGuardTests
{
    private static readonly string[] ForbiddenDeliveryTokens =
    [
        "ArchLucid.Notifications",
        "IEmailSender",
        "SendEmailAsync",
        "INotificationDelivery",
        "DeliverNotice",
        "SendCustomerNotice",
    ];

    [Fact]
    public void HistoricalRevalidation_sources_do_not_reference_live_customer_notice_delivery()
    {
        string root = FindHistoricalRevalidationDirectory();

        foreach (string path in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string name = Path.GetFileName(path);

            if (name.EndsWith("GuardTests.cs", StringComparison.Ordinal))
            {
                continue;
            }

            string text = File.ReadAllText(path);

            foreach (string token in ForbiddenDeliveryTokens)
            {
                Assert.False(
                    text.Contains(token, StringComparison.Ordinal),
                    $"FND-111 4c: '{path}' must not reference live delivery token '{token}'.");
            }
        }
    }

    [Fact]
    public void Offline_notice_preview_types_remain_preview_only_in_public_contract_comments()
    {
        string previewPath = Path.Combine(
            FindHistoricalRevalidationDirectory(),
            "HistoricalCorrectionNoticePreview.cs");

        string text = File.ReadAllText(previewPath);

        Assert.Contains("Does not deliver customer notices", text, StringComparison.Ordinal);
        Assert.DoesNotMatch(
            new Regex(@"public\s+static\s+.*\s+Send", RegexOptions.CultureInvariant),
            text);
    }

    [Fact]
    public void Replay_Historical_campaign_sources_do_not_reference_live_customer_notice_delivery()
    {
        string replayRoot = FindApplicationSubdirectory("Replay", "Historical");

        foreach (string path in Directory.EnumerateFiles(replayRoot, "*.cs", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(path);

            foreach (string token in ForbiddenDeliveryTokens)
            {
                Assert.False(
                    text.Contains(token, StringComparison.Ordinal),
                    $"FND-111 4c: '{path}' must not reference live delivery token '{token}'.");
            }
        }
    }

    [Fact]
    public void HistoricalCorrectionMaterialityAssessment_remains_internal_to_application_layer()
    {
        string applicationRoot = FindApplicationProjectRoot();

        foreach (string path in Directory.EnumerateFiles(applicationRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (path.Contains($"{Path.DirectorySeparatorChar}HistoricalRevalidation{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            if (path.Contains("Fnd111NoLiveCustomerNoticeDeliveryGuardTests", StringComparison.Ordinal))
            {
                continue;
            }

            string text = File.ReadAllText(path);

            Assert.False(
                text.Contains("HistoricalCorrectionMaterialityAssessment.Assess", StringComparison.Ordinal),
                $"Only HistoricalRevalidation may call offline Assess; found reference in '{path}'.");
        }
    }

    private static string FindHistoricalRevalidationDirectory() =>
        FindApplicationSubdirectory("Analysis", "HistoricalRevalidation");

    private static string FindApplicationSubdirectory(params string[] segments)
    {
        string root = FindApplicationProjectRoot();
        string candidate = Path.Combine(root, Path.Combine(segments));

        if (!Directory.Exists(candidate))
        {
            throw new DirectoryNotFoundException($"Application subdirectory was not found: {candidate}");
        }

        return candidate;
    }

    private static string FindApplicationProjectRoot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, "ArchLucid.Application");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException("ArchLucid.Application directory was not found.");
    }
}