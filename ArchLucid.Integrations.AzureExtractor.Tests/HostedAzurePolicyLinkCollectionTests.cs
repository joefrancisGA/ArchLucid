using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Application.InfraEvidence.SecureNowPolicy;

using Microsoft.Extensions.Logging.Abstractions;

using Xunit;

namespace ArchLucid.Integrations.AzureExtractor.Tests;

[Trait("Category", "Unit")]
public sealed class HostedAzurePolicyLinkCollectionTests
{
    private const string Subscription = "11111111-1111-1111-1111-111111111111";
    private const string Scope = "/subscriptions/" + Subscription;
    private const string Provider = "/providers/Microsoft.Authorization/";
    private const string Exemptions = Scope + Provider + "policyExemptions";
    private const string Enrollments = Scope + Provider + "policyEnrollments";
    private const string Assignment = Scope + Provider + "policyAssignments/baseline";
    private const string Storage = Scope + "/resourceGroups/platform/providers/Microsoft.Storage/storageAccounts/demo";
    private const string Definition = Provider + "policyDefinitions/8c6a50c6-9ffd-4ae7-986f-5fa6111f9a54";
    private const string Token = "unit-test-token";

    [Fact]
    public async Task Both_GET_lists_keep_scope_follow_pages_and_preserve_only_evaluator_fields()
    {
        List<string> requests = [];
        using HttpClient http = new(new Handler((request, _) =>
        {
            var uri = AssertRequest(request);
            requests.Add(uri.PathAndQuery);
            return Task.FromResult(uri.AbsolutePath switch
            {
                Exemptions when !uri.Query.Contains("skiptoken", StringComparison.Ordinal) => Page(
                    [Row(Exemptions + "/parent")],
                    "https://management.azure.com" + Exemptions + "?api-version=2022-07-01-preview&$skiptoken=2"),
                Exemptions => Page([Row(Storage + Provider + "policyExemptions/child")]),
                Enrollments => Page([Row(Enrollments + "/enrolled")]),
                _ => throw new InvalidOperationException("Unexpected request."),
            });
        }));
        DateTimeOffset before = TimeProvider.System.GetUtcNow();

        HostedAzurePolicyLinkCapture capture = await Client(http)
            .ListSubscriptionPolicyLinksAsync(Token, Subscription, CancellationToken.None);

        Assert.Equal(Scope, capture.Scope);
        Assert.Equal(new[]
        {
            Exemptions + "?api-version=2022-07-01-preview",
            Exemptions + "?api-version=2022-07-01-preview&$skiptoken=2",
            Enrollments + "?api-version=2026-01-01-preview",
        }, requests);
        Assert.Equal("complete", capture.Exemptions.Status);
        Assert.Equal("complete", capture.Enrollments.Status);
        Assert.InRange(capture.Exemptions.ObservedAtUtc, before, TimeProvider.System.GetUtcNow());
        Assert.InRange(capture.Enrollments.ObservedAtUtc, capture.Exemptions.ObservedAtUtc, TimeProvider.System.GetUtcNow());
        Assert.Equal(2, capture.Exemptions.Rows.Count);
        var row = Assert.Single(capture.Enrollments.Rows);
        var properties = row.GetProperty("properties");
        Assert.Equal(Assignment, properties.GetProperty("policyAssignmentId").GetString());
        Assert.True(properties.TryGetProperty("resourceSelectors", out _));
        Assert.False(properties.TryGetProperty("metadata", out _));
        Assert.False(properties.TryGetProperty("description", out _));
        Assert.True(capture.Exemptions.Rows[0].GetProperty("properties").TryGetProperty("expiresOn", out _));
    }

    [Theory]
    [InlineData("denied", "unavailable", 0, 1)]
    [InlineData("empty", "complete", 0, 1)]
    [InlineData("later-failure", "partial", 1, 2)]
    [InlineData("wrong-resource-list", "partial", 1, 1)]
    [InlineData("invalid-row", "partial", 1, 1)]
    [InlineData("conflicting-duplicate", "partial", 1, 1)]
    public async Task Exemption_coverage_reports_usable_prefix_without_masking_independent_enrollment(
        string variant, string expected, int rowCount, int expectedCalls)
    {
        int exemptionRequests = 0;
        int enrollmentRequests = 0;
        using HttpClient http = new(new Handler((request, _) =>
        {
            var uri = AssertRequest(request);
            if (uri.AbsolutePath == Enrollments)
            {
                enrollmentRequests++;
                return Task.FromResult(Page([Row(Enrollments + "/valid")]));
            }
            Assert.Equal(Exemptions, uri.AbsolutePath);
            exemptionRequests++;
            var valid = Row(Exemptions + "/valid");
            return Task.FromResult(variant switch
            {
                "denied" => new HttpResponseMessage(HttpStatusCode.Forbidden),
                "empty" => Page([]),
                "later-failure" when exemptionRequests == 1 => Page([valid],
                    "https://management.azure.com" + Exemptions + "?$skiptoken=page2"),
                "later-failure" => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
                "wrong-resource-list" => Page([valid], "https://management.azure.com" + Enrollments + "?$skiptoken=page2"),
                "invalid-row" => Page([valid, Row(Exemptions + "/invalid", "/not-a-policy-assignment")]),
                "conflicting-duplicate" => Page([valid, Row(Exemptions + "/valid", Assignment + "-different")]),
                _ => throw new InvalidOperationException("Unexpected case."),
            });
        }));

        HostedAzurePolicyLinkCapture capture = await Client(http)
            .ListSubscriptionPolicyLinksAsync(Token, Subscription, CancellationToken.None);

        Assert.Equal(expectedCalls, exemptionRequests);
        Assert.Equal(1, enrollmentRequests);
        Assert.Equal(expected, capture.Exemptions.Status);
        Assert.Equal(rowCount, capture.Exemptions.Rows.Count);
        Assert.Equal("complete", capture.Enrollments.Status);
        Assert.Single(capture.Enrollments.Rows);
    }

    [Fact]
    public async Task Caller_cancellation_is_not_returned_as_a_successful_or_partial_capture()
    {
        using CancellationTokenSource cancellation = new();
        int requests = 0;
        using HttpClient http = new(new Handler((_, token) =>
        {
            requests++;
            cancellation.Cancel();
            return Task.FromCanceled<HttpResponseMessage>(token);
        }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client(http)
            .ListSubscriptionPolicyLinksAsync(Token, Subscription, cancellation.Token));
        Assert.Equal(1, requests);
    }

    [Fact]
    public async Task Raw_assignment_read_uses_an_API_version_that_supports_Enroll()
    {
        using HttpClient http = new(new Handler((request, _) =>
        {
            Uri uri = AssertRequest(request);
            Assert.Equal(Scope + Provider + "policyAssignments?api-version=2025-11-01", uri.PathAndQuery);
            return Task.FromResult(Page([AssignmentRow()]));
        }));

        JsonElement row = Assert.Single(await Client(http)
            .ListSubscriptionPolicyAssignmentDocumentsAsync(Token, Subscription, CancellationToken.None));
        Assert.Equal("Enroll", row.GetProperty("properties").GetProperty("enforcementMode").GetString());
    }

    [Theory]
    [InlineData("complete", "complete", true, false, AzurePolicyBaselineEnforcement.Exempt, AzurePolicyBaselineEnrollment.Enrolled)]
    [InlineData("complete", "complete", false, false, AzurePolicyBaselineEnforcement.Deny, AzurePolicyBaselineEnrollment.Enrolled)]
    [InlineData("complete", "complete", true, true, AzurePolicyBaselineEnforcement.Unknown, AzurePolicyBaselineEnrollment.Enrolled)]
    [InlineData("partial", "complete", true, false, AzurePolicyBaselineEnforcement.Unknown, AzurePolicyBaselineEnrollment.Enrolled)]
    [InlineData("unavailable", "complete", false, false, AzurePolicyBaselineEnforcement.Unknown, AzurePolicyBaselineEnrollment.Enrolled)]
    [InlineData("complete", "partial", false, false, AzurePolicyBaselineEnforcement.Unknown, AzurePolicyBaselineEnrollment.Unknown)]
    [InlineData("complete", "unavailable", false, false, AzurePolicyBaselineEnforcement.Unknown, AzurePolicyBaselineEnrollment.Unknown)]
    public void Hosted_zip_uses_fresh_complete_lists_without_overstating_resource_configuration(
        string exemptionStatus, string enrollmentStatus, bool hasExemption, bool unrelatedManagementGroup,
        AzurePolicyBaselineEnforcement effective, AzurePolicyBaselineEnrollment enrolled)
    {
        var captured = new DateTimeOffset(2026, 11, 30, 15, 0, 0, TimeSpan.Zero);
        var observed = captured.AddMinutes(2);
        var group = "/providers/Microsoft.Management/managementGroups/ancestor";
        JsonElement[] exemptions = hasExemption
            ? [Row((unrelatedManagementGroup ? group + Provider + "policyExemptions" : Exemptions) + "/exception")]
            : [];
        var links = new HostedAzurePolicyLinkCapture(Scope, new(exemptionStatus, observed, exemptions),
            new(enrollmentStatus, observed, enrollmentStatus == "unavailable" ? [] : [Row(Enrollments + "/enrolled")]));
        byte[] bytes = BuildFixtureZip(links, captured);

        using ZipArchive archive = new(new MemoryStream(bytes));
        using JsonDocument document = JsonDocument.Parse(archive.GetEntry("policy.json")!.Open());
        var metadata = document.RootElement.GetProperty("policyLinkEvidence");
        Assert.Equal(Scope, metadata.GetProperty("scope").GetString());
        Assert.Equal(exemptionStatus, metadata.GetProperty("exemptions").GetProperty("status").GetString());
        Assert.Equal(exemptions.Length, metadata.GetProperty("exemptions").GetProperty("recordCount").GetInt32());
        Assert.Equal(observed, metadata.GetProperty("enrollments").GetProperty("observedAtUtc").GetDateTimeOffset());

        var report = AzurePolicyBaselineAssessment.Assess(bytes, observed.AddMinutes(1));
        var sharedKey = Assert.Single(report.Assessments, a => a.Control == AzurePolicyBaselineControl.StorageSharedKey);
        var evaluated = Assert.Single(sharedKey.ObservedAssignments);
        Assert.Equal(AzurePolicyBaselineCompliance.NonCompliant, sharedKey.ActualConfiguration);
        Assert.Equal(AzurePolicyReportedCompliance.NonCompliant, evaluated.ReportedCompliance);
        Assert.Equal(effective, evaluated.EffectivePolicy);
        Assert.Equal(enrolled, evaluated.Enrollment);
    }

    [Theory]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("different-scope")]
    [InlineData("wrong-count")]
    [InlineData("missing-array")]
    [InlineData("invalid-record")]
    [InlineData("invalid-schema")]
    public void An_untrustworthy_exemption_coverage_claim_cannot_turn_an_insights_state_into_deny(string variant)
    {
        var captured = new DateTimeOffset(2026, 11, 30, 15, 0, 0, TimeSpan.Zero);
        var links = new HostedAzurePolicyLinkCapture(Scope, new("complete", captured, []),
            new("complete", captured, [Row(Enrollments + "/enrolled")]));
        using MemoryStream stream = new();
        stream.Write(BuildFixtureZip(links, captured));
        stream.Position = 0;
        using (ZipArchive archive = new(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            var entry = archive.GetEntry("policy.json")!;
            JsonObject document;
            using (Stream input = entry.Open())
                document = JsonNode.Parse(input)!.AsObject();
            var metadata = document["policyLinkEvidence"]!.AsObject();
            var exemptions = metadata["exemptions"]!.AsObject();
            switch (variant)
            {
                case "stale":
                    exemptions["observedAtUtc"] = captured.AddDays(-2).ToString("O");
                    break;
                case "future":
                    exemptions["observedAtUtc"] = captured.AddDays(1).ToString("O");
                    break;
                case "different-scope":
                    metadata["scope"] = Scope + "/resourceGroups/sibling";
                    break;
                case "wrong-count":
                    exemptions["recordCount"] = 1;
                    break;
                case "missing-array":
                    Assert.True(document.Remove("policyExemptions"));
                    break;
                case "invalid-record":
                    exemptions["recordCount"] = 1;
                    document["policyExemptions"] = JsonNode.Parse("""[{"id":"/not-an-exemption"}]""");
                    break;
                case "invalid-schema":
                    metadata["schemaVersion"] = 2;
                    break;
                default:
                    throw new InvalidOperationException("Unexpected case.");
            }
            entry.Delete();
            using Stream output = archive.CreateEntry("policy.json").Open();
            JsonSerializer.Serialize(output, document);
        }

        var report = AzurePolicyBaselineAssessment.Assess(stream.ToArray(), captured.AddMinutes(1));
        var row = Assert.Single(report.Assessments, a => a.Control == AzurePolicyBaselineControl.StorageSharedKey);
        var assignment = Assert.Single(row.ObservedAssignments);
        Assert.Equal(AzurePolicyBaselineEnforcement.Unknown, assignment.EffectivePolicy);
        Assert.Equal(AzurePolicyReportedCompliance.NonCompliant, assignment.ReportedCompliance);
        Assert.Equal(AzurePolicyBaselineCompliance.NonCompliant, row.ActualConfiguration);
    }

    private static byte[] BuildFixtureZip(HostedAzurePolicyLinkCapture links, DateTimeOffset captured)
    {
        var state = JsonSerializer.SerializeToElement(new
        {
            resourceId = Storage, timestamp = captured, policyAssignmentId = Assignment, policyAssignmentScope = Scope,
            policyDefinitionId = Definition, complianceState = "NonCompliant", policyDefinitionAction = "Deny",
        });
        var compliance = new HostedAzurePolicyComplianceDocument
        {
            CollectionTimestampUtc = captured.ToString("O"), Scope = Scope, RecordCount = 1, Records = [state],
        };
        return HostedAzureExtractorZipBuilder.BuildZip(Subscription,
            [new("Microsoft.Storage/storageAccounts", Storage, "demo", "eastus", null, null,
                new Dictionary<string, object?> { ["allowSharedKeyAccess"] = true })],
            false, captured, policyAssignmentDocuments: [AssignmentRow()], policyComplianceDocument: compliance,
            policyLinks: links);
    }

    private static JsonElement AssignmentRow() => JsonSerializer.SerializeToElement(new
    {
        id = Assignment,
        properties = new
        {
            scope = Scope, policyDefinitionId = Definition, enforcementMode = "Enroll",
            parameters = new { effect = new { value = "Deny" } },
        },
    });

    private static Uri AssertRequest(HttpRequestMessage request)
    {
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal(Token, request.Headers.Authorization?.Parameter);
        Uri uri = Assert.IsType<Uri>(request.RequestUri);
        Assert.Equal("management.azure.com", uri.Host);
        return uri;
    }

    private static JsonElement Row(string id, string assigned = Assignment) => JsonSerializer.SerializeToElement(new
    {
        id,
        properties = new
        {
            policyAssignmentId = assigned,
            policyDefinitionReferenceIds = Array.Empty<string>(),
            resourceSelectors = new[] { new { selectors = new[] { new { kind = "resourceLocation", @in = new[] { "eastus" } } } } },
            expiresOn = "2026-12-01T00:00:00Z",
            metadata = new { note = "not collected" },
            description = "not collected",
        },
    });

    private static HttpResponseMessage Page(JsonElement[] rows, string? nextLink = null) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(new { value = rows, nextLink })),
    };

    private static GetOnlyHostedAzureArmReadClient Client(HttpClient http) =>
        new(http, NullLogger<GetOnlyHostedAzureArmReadClient>.Instance);

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request, cancellationToken);
    }
}
