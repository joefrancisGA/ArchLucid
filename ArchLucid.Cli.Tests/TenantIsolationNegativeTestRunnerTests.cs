using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Cli.Commands;
using ArchLucid.Core.Pagination;

using FluentAssertions;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TenantIsolationNegativeTestRunnerTests
{
    private const string BaseUrl = "https://pilot.archlucid.test";
    private const string RunId = "aaaaaaaa-1111-1111-1111-111111111111";

    [Fact]
    public void Parse_RejectsValueOptionWithoutValue()
    {
        Action parse = () => TenantIsolationNegativeTestOptions.Parse(["--run-id", "--json"]);

        parse.Should()
            .Throw<ArgumentException>()
            .WithMessage("*--run-id*requires a value*");
    }

    [Fact]
    public void Parse_RejectsBlankValueForRunId()
    {
        Action blank = () => TenantIsolationNegativeTestOptions.Parse(["--run-id", ""]);
        Action whitespace = () => TenantIsolationNegativeTestOptions.Parse(["--run-id", "   "]);

        blank.Should().Throw<ArgumentException>().WithMessage("*--run-id*requires a value*");
        whitespace.Should().Throw<ArgumentException>().WithMessage("*--run-id*requires a value*");
    }

    [Fact]
    public void Parse_TrimsRunIdValue()
    {
        TenantIsolationNegativeTestOptions options = TenantIsolationNegativeTestOptions.Parse(
            ["--run-id", "  aaaaaaaa-1111-1111-1111-111111111111  "]);

        options.RunId.Should().Be("aaaaaaaa-1111-1111-1111-111111111111");
    }

    [Fact]
    public void Parse_UsesTheLastRunIdWhenTheFlagIsRepeated()
    {
        TenantIsolationNegativeTestOptions options = TenantIsolationNegativeTestOptions.Parse(
        [
            "--run-id", "aaaaaaaa-1111-1111-1111-111111111111",
            "--run-id", "bbbbbbbb-2222-2222-2222-222222222222",
        ]);

        options.RunId.Should().Be("bbbbbbbb-2222-2222-2222-222222222222");
    }

    [Fact]
    public void Parse_RejectsNonGuidAlternateTenantId()
    {
        Action parse = () => TenantIsolationNegativeTestOptions.Parse(
        [
            "--run-id", "aaaaaaaa-1111-1111-1111-111111111111",
            "--alternate-tenant-id", "not-a-guid",
        ]);

        parse.Should().Throw<ArgumentException>().WithMessage("*--alternate-tenant-id*requires a GUID*");
    }
    [Fact]
    public void Parse_RejectsALaterBlankRunIdAfterAValidOne()
    {
        Action laterBlank = () => TenantIsolationNegativeTestOptions.Parse(
        [
            "--run-id", "aaaaaaaa-1111-1111-1111-111111111111",
            "--run-id", "",
        ]);

        laterBlank.Should().Throw<ArgumentException>().WithMessage("*--run-id*requires a value*");
    }

    [Fact]
    public void EvaluateDenyStatus_Treats404And403AsPass()
    {
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(404).Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(403).Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(401).Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(200).Should().Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public void EvaluateDenyStatus_Treats429AsFailNotSkip()
    {
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(429)
            .Should()
            .Be(TenantIsolationNegativeTestVerdict.Fail, "rate limits block verification conservatively rather than silently passing isolation");
    }

    [Fact]
    public void EvaluateDenyStatus_Treats503AsSkip()
    {
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(503)
            .Should()
            .Be(TenantIsolationNegativeTestVerdict.Skip, "server errors skip deny-status probes instead of false-passing isolation");
    }

    [Fact]
    public void TryFindRunIdInRunList_FallsBackToSubstringSearchWhenJsonMalformed()
    {
        string json = $$"""not-json-prefix "runId": "{{RunId}}" garbage suffix""";

        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, RunId)
            .Should()
            .BeTrue("malformed list payloads fall back to substring search and fail closed on embedded foreign ids");
    }

    [Fact]
    public void DeriveOverallVerdict_LiveModeDowngradesPassWhenCrossTenantProbeSkipped()
    {
        List<TenantIsolationNegativeTestProbeResult> probes =
        [
            new() { Name = "primary-scope-run-visible", Verdict = TenantIsolationNegativeTestVerdict.Pass },
            new() { Name = "cross-tenant-run-get", Verdict = TenantIsolationNegativeTestVerdict.Skip },
        ];

        TenantIsolationNegativeTestAggregator.DeriveOverallVerdict(probes, liveApiMode: true)
            .Should()
            .Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public void DeriveOverallVerdict_OfflineModeAllowsPassWhenCrossTenantProbeSkipped()
    {
        List<TenantIsolationNegativeTestProbeResult> probes =
        [
            new() { Name = "offline-scenario:cross-tenant-run-list", Verdict = TenantIsolationNegativeTestVerdict.Skip },
            new() { Name = "offline-scenario:cross-tenant-run-get", Verdict = TenantIsolationNegativeTestVerdict.Pass },
        ];

        TenantIsolationNegativeTestAggregator.DeriveOverallVerdict(probes, liveApiMode: false)
            .Should()
            .Be(TenantIsolationNegativeTestVerdict.Pass);
    }

    [Fact]
    public void DeriveOverallVerdict_FailsWhenAnyProbeFails()
    {
        List<TenantIsolationNegativeTestProbeResult> probes =
        [
            new() { Verdict = TenantIsolationNegativeTestVerdict.Pass },
            new() { Verdict = TenantIsolationNegativeTestVerdict.Fail },
        ];

        TenantIsolationNegativeTestAggregator.DeriveOverallVerdict(probes)
            .Should()
            .Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public void TryFindRunIdInRunList_DetectsForeignRunId()
    {
        string json = """
                      {
                        "items": [
                          { "runId": "bbbbbbbb-2222-2222-2222-222222222222" },
                          { "runId": "aaaaaaaa-1111-1111-1111-111111111111" }
                        ]
                      }
                      """;

        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, RunId).Should().BeTrue();
        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, "missing-run").Should().BeFalse();
    }

    [Fact]
    public void TryFindRunIdInRunList_MatchesCompactListRunIdWhenProbeUsesDashedGuid()
    {
        string json = """
                      {
                        "items": [
                          { "runId": "aaaaaaaa111111111111111111111111" }
                        ]
                      }
                      """;

        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, "aaaaaaaa-1111-1111-1111-111111111111")
            .Should()
            .BeTrue("run list payloads use N-format ids while operators often pass dashed run ids");
    }

    [Fact]
    public void TryFindRunIdInRunList_IgnoresPascalCaseRunIdProperty()
    {
        string json = """
                      {
                        "items": [
                          { "RunId": "aaaaaaaa-1111-1111-1111-111111111111" }
                        ]
                      }
                      """;

        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, RunId)
            .Should()
            .BeFalse("product API serializes run list items with camelCase runId via ArchLucidApiJsonSerializerOptions");
    }

    [Fact]
    public void TryFindRunIdInRunList_IgnoresNestedRunIdPropertyNotUsedByRunSummaryResponse()
    {
        string json = """
                      {
                        "items": [
                          { "summary": { "runId": "aaaaaaaa-1111-1111-1111-111111111111" } }
                        ]
                      }
                      """;

        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, RunId)
            .Should()
            .BeFalse("AuthorityReadsController.ListRuns returns CursorPagedResponse items with top-level RunSummaryResponse.runId only");
    }

    [Fact]
    public void TryFindRunIdInRunList_DetectsForeignRunIdWhenListItemRunIdIsJsonGuid()
    {
        Guid foreignRunId = Guid.Parse(RunId);
        string json = JsonSerializer.Serialize(
            new
            {
                items = new[]
                {
                    new { runId = foreignRunId },
                },
            },
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            });

        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, RunId)
            .Should()
            .BeTrue("GET /v1/runs returns RunSummaryResponse.RunId as a JSON Guid string; probe must still match dashed --run-id input");
    }

    [Fact]
    public void EvaluateDenyStatus_Treats409AsFailNotPass()
    {
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(409)
            .Should()
            .Be(TenantIsolationNegativeTestVerdict.Fail, "sealed-manifest hash conflicts are not treated as denied access; fail closed instead of false-passing isolation");
    }

    [Fact]
    public void EvaluateDenyStatus_Treats3xxAsFailNotPass()
    {
        TenantIsolationNegativeTestAggregator.EvaluateDenyStatus(302)
            .Should()
            .Be(TenantIsolationNegativeTestVerdict.Fail, "redirects are not denied-access signals and must not false-pass cross-tenant deny probes");
    }

    [Fact]
    public void TryFindRunIdInRunList_DetectsForeignRunIdInRootLevelArray()
    {
        string json = """
                      [
                        { "runId": "bbbbbbbb-2222-2222-2222-222222222222" },
                        { "runId": "aaaaaaaa-1111-1111-1111-111111111111" }
                      ]
                      """;

        TenantIsolationNegativeTestAggregator.TryFindRunIdInRunList(json, RunId)
            .Should()
            .BeTrue("malformed or legacy bare-array payloads still scan top-level runId values");
    }

    [Fact]
    public void TryParseRunListContinuation_ReturnsCursorWhenHasMore()
    {
        string json = """
                      {
                        "items": [],
                        "hasMore": true,
                        "nextCursor": "opaque-cursor-token"
                      }
                      """;

        TenantIsolationNegativeTestAggregator.TryParseRunListContinuation(json, out string? nextCursor)
            .Should()
            .BeTrue();
        nextCursor.Should().Be("opaque-cursor-token");
    }

    [Fact]
    public void RunListPayloadIsScannable_RejectsCursorPageObjectWithoutItemsArray()
    {
        string json = """
                      {
                        "hasMore": false
                      }
                      """;

        TenantIsolationNegativeTestAggregator.RunListPayloadIsScannable(json)
            .Should()
            .BeFalse("canonical GET /v1/runs responses use CursorPagedResponse with an items array");
    }

    [Fact]
    public void RunListClaimsMorePages_DetectsHasMoreWhenNextCursorMissing()
    {
        string json = """
                      {
                        "items": [],
                        "hasMore": true
                      }
                      """;

        TenantIsolationNegativeTestAggregator.RunListClaimsMorePages(json).Should().BeTrue();
        TenantIsolationNegativeTestAggregator.TryParseRunListContinuation(json, out _).Should().BeFalse();
    }

    [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenHasMoreTrueWithoutNextCursor()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(path, "/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = new[] { new { runId = "bbbbbbbb-2222-2222-2222-222222222222" } },
                            hasMore = true,
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("scan incomplete", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_FailsRunListProbeWhenForeignRunIdOnlyVisibleWithFullTakePage()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string query = req.RequestUri.Query;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(path, "/v1/runs", StringComparison.Ordinal))
                    {
                        if (query.Contains("cursor=page-2", StringComparison.OrdinalIgnoreCase))
                        {
                            return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                            {
                                items = new[] { new { runId = "aaaaaaaa111111111111111111111111" } },
                                hasMore = false,
                            }));
                        }

                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = Enumerable.Range(0, RunPagination.MaxTake)
                                .Select(static i => new { runId = $"bbbbbbbb2222222222222222222222{i:00}" })
                                .ToArray(),
                            hasMore = true,
                            nextCursor = "page-2",
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list" && probe.Verdict == TenantIsolationNegativeTestVerdict.Fail);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public async Task RunLiveAsync_RunListProbeUsesMaxTakeOnInitialAndCursorPages()
    {
        List<string> runListQueries = [];

        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string query = req.RequestUri.Query;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(path, "/v1/runs", StringComparison.Ordinal))
                    {
                        runListQueries.Add(query);

                        if (query.Contains("cursor=page-2", StringComparison.OrdinalIgnoreCase))
                        {
                            return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                            {
                                items = Array.Empty<object>(),
                                hasMore = false,
                            }));
                        }

                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = Enumerable.Range(0, RunPagination.MaxTake)
                                .Select(static i => new { runId = $"eeeeeeee5555555555555555555555{i:00}" })
                                .ToArray(),
                            hasMore = true,
                            nextCursor = "page-2",
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        runListQueries.Should().HaveCount(2);
        runListQueries.Should().OnlyContain(query => ParseTakeQueryValue(query) == RunPagination.MaxTake);
        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list" && probe.Verdict == TenantIsolationNegativeTestVerdict.Pass);
    }

    [Fact]
    public async Task RunLiveAsync_FailsRunListProbeWhenForeignRunIdAppearsOnSecondCursorPage()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string query = req.RequestUri.Query;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(path, "/v1/runs", StringComparison.Ordinal))
                    {
                        if (query.Contains("cursor=older-page", StringComparison.OrdinalIgnoreCase))
                        {
                            return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                            {
                                items = new[] { new { runId = "aaaaaaaa111111111111111111111111" } },
                                hasMore = false,
                            }));
                        }

                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = Enumerable.Range(0, RunPagination.MaxTake)
                                .Select(static i => new { runId = $"cccccccc3333333333333333333333{i:00}" })
                                .ToArray(),
                            hasMore = true,
                            nextCursor = "older-page",
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list" && probe.Verdict == TenantIsolationNegativeTestVerdict.Fail);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public async Task RunLiveAsync_FailsRunListProbeWhenForeignRunIdUsesCompactFormat()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = new[] { new { runId = "aaaaaaaa111111111111111111111111" } },
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list" && probe.Verdict == TenantIsolationNegativeTestVerdict.Fail);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public void RunOffline_WithFixtures_ReportsPassAndFailScenarios()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = runner.RunOffline(
            repositoryRoot!,
            new TenantIsolationNegativeTestOptions());

        report.LiveApiMode.Should().BeFalse();
        report.Probes.Should().Contain(probe => probe.Verdict == TenantIsolationNegativeTestVerdict.Pass);
        report.Probes.Should().Contain(probe => probe.Verdict == TenantIsolationNegativeTestVerdict.Fail);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        report.UnexpectedSuccessCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task RunLiveAsync_WithStubbedDenyResponses_PassesCrossTenantProbes()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = new[] { new { runId = "bbbbbbbb-2222-2222-2222-222222222222" } },
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        report.Probes.Should().OnlyContain(probe => probe.Verdict != TenantIsolationNegativeTestVerdict.Fail);
        report.Probes.Should().Contain(probe => probe.Name == "cross-tenant-run-get" && probe.Verdict == TenantIsolationNegativeTestVerdict.Pass);
    }

    [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenPaginationCapReachedBeforeExhaustingList()
    {
        int runListCalls = 0;
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(path, "/v1/runs", StringComparison.Ordinal))
                    {
                        runListCalls += 1;

                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = Enumerable.Range(0, RunPagination.MaxTake)
                                .Select(static i => new { runId = $"dddddddd4444444444444444444444{i:00}" })
                                .ToArray(),
                            hasMore = true,
                            nextCursor = $"page-{runListCalls}",
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        runListCalls.Should().Be(50);
        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("scan incomplete", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceivesUnauthorized()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                        return Task.FromResult(JsonResponse(HttpStatusCode.Unauthorized, new { items = Array.Empty<object>() }));

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list" && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives429()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                        return Task.FromResult(JsonResponse((HttpStatusCode)429, new { title = "Too many requests" }));

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_SkipsCrossTenantRunListProbeOnServerError()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                        return Task.FromResult(JsonResponse(HttpStatusCode.InternalServerError, new { title = "Server error" }));

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list" && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_WithAllCrossTenantServerErrors_ReportsOverallSkip()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                    return Task.FromResult(JsonResponse(HttpStatusCode.InternalServerError, new { title = "Server error" }));

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        report.Probes.Should().OnlyContain(probe =>
            probe.Verdict == TenantIsolationNegativeTestVerdict.Pass
            || probe.Verdict == TenantIsolationNegativeTestVerdict.Skip);
        report.Probes.Should().Contain(probe =>
            probe.Name == "primary-scope-run-visible" && probe.Verdict == TenantIsolationNegativeTestVerdict.Pass);
        report.Probes.Should().Contain(probe =>
            probe.Verdict == TenantIsolationNegativeTestVerdict.Skip && probe.Name != "primary-scope-run-visible");
    }

    [Fact]
    public async Task RunLiveAsync_WhenPrimaryRunInvisible_SkipsCrossTenantProbesAndReportsFail()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Run not found" }));

                return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().ContainSingle(probe => probe.Name == "primary-scope-run-visible");
        report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public async Task RunLiveAsync_WhenPrimaryRunReturns401_SkipsCrossTenantProbesAndReportsFail()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.Unauthorized, new { title = "Unauthorized" }));

                return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().ContainSingle(probe => probe.Name == "primary-scope-run-visible");
        report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives408()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                        return Task.FromResult(JsonResponse((HttpStatusCode)408, new { title = "Request timeout" }));

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives200WithoutItemsArray()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { hasMore = false }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives204NoContent()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

                [Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives202Accepted()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
                        {
                            Content = new StringContent("""{"items":[],"hasMore":false}""", System.Text.Encoding.UTF8, "application/json"),
                        });
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

[Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives206PartialContent()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.PartialContent)
                        {
                            Content = new StringContent("""{"items":[],"hasMore":false}""", System.Text.Encoding.UTF8, "application/json"),
                        });
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

[Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives203NonAuthoritative()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NonAuthoritativeInformation));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

[Fact]
    public async Task RunLiveAsync_SkipsRunListProbeWhenAlternateScopeReceives205ResetContent()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {
                    if (path.StartsWith("/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ResetContent));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().Contain(probe =>
            probe.Name == "cross-tenant-run-list"
            && probe.Verdict == TenantIsolationNegativeTestVerdict.Skip
            && probe.ObservedOutcome.Contains("run list unavailable", StringComparison.OrdinalIgnoreCase));
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
    }

    [Fact]
    public async Task RunLiveAsync_WhenPrimaryRunReturns503_SkipsCrossTenantProbesAndReportsFail()
    {
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;

                if (path.EndsWith($"/v1/architecture/review/{RunId}", StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.ServiceUnavailable, new { title = "Unavailable" }));

                return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = RunId });

        report.Probes.Should().ContainSingle(probe => probe.Name == "primary-scope-run-visible");
        report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
    }

    [Fact]
    public void RunOffline_FailsExcludeRunIdProbeWhenManifestMarksSkipButObservedOutcomeClaimsForeignRunIdPresent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-skip-verdict-with-leak-copy",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId present",
                                        "observedStatusCode": 200,
                                        "evidence": "manifest skip disagrees with captured live leak outcome",
                                        "foreignRunIdVisible": false,
                                        "verdict": "skip"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_PassesExcludeRunIdProbeWhenManifestMarksSkipButObservedOutcomeIsVerifiedAbsent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-skip-verdict-with-absent-copy",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "manifest skip disagrees with verified absent list outcome",
                                        "foreignRunIdVisible": false,
                                        "verdict": "skip"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenManifestMarksSkipForScanTruncation()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-scan-truncated",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; scan incomplete before run list exhausted",
                                        "observedStatusCode": 200,
                                        "evidence": "pagination cap reached before foreign runId could be excluded",
                                        "foreignRunIdVisible": false,
                                        "verdict": "skip"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_PassesExcludeRunIdProbeWhenManifestStatusCodeDisagreesWithVerifiedAbsentOutcome()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-absent-field-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 404,
                                        "evidence": "manifest status code disagrees with captured verified-absent list outcome",
                                        "foreignRunIdVisible": false,
                                        "runListPayloadScannable": true,
                                        "verdict": "skip"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenManifestStatusCodeIsServerErrorButOutcomeClaimsVerifiedAbsent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-absent-server-error-field",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 503,
                                        "evidence": "manifest status code is server error while outcome copy claims verified absent",
                                        "foreignRunIdVisible": false,
                                        "runListPayloadScannable": true,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_PassesExcludeRunIdProbeWhenManifestOmitsStatusCodeButObservedOutcomeIs200Absent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-absent-copy-only",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "evidence": "fixture captured absent list outcome without persisting status code",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_FailsExcludeRunIdProbeWhenManifestMarksForeignRunIdVisibleWithoutStatusCode()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-leak-flag-only",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "evidence": "fixture boolean records leak without status code",
                                        "foreignRunIdVisible": true,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_FailsExcludeRunIdProbeWhenManifestObservedOutcomeClaimsForeignRunIdPresent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-leak-copy-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId present",
                                        "observedStatusCode": 200,
                                        "evidence": "manifest boolean disagrees with captured live outcome",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenManifestObservedOutcomeIsScanIncomplete()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-scan-incomplete",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; scan incomplete before run list exhausted",
                                        "observedStatusCode": 200,
                                        "evidence": "pagination cap reached before foreign runId could be excluded",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_FailsExcludeRunIdProbeWhenUnscannableManifestStillRecordsForeignRunIdPresent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-unscannable-with-leak-copy",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId present",
                                        "observedStatusCode": 200,
                                        "evidence": "live scan flagged leak before list payload was deemed unscannable",
                                        "foreignRunIdVisible": false,
                                        "runListPayloadScannable": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenManifestMarksRunListPayloadUnscannable()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-non-scannable",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "alternate scope returned 200 without a CursorPagedResponse items array",
                                        "foreignRunIdVisible": false,
                                        "runListPayloadScannable": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenManifestObservedStatusIs204NoContent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-no-content",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 204",
                                        "observedStatusCode": 204,
                                        "evidence": "alternate scope received empty run list response",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenStatusIs205ButOutcomeClaimsHttp200Absent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();
        repositoryRoot.Should().NotBeNull();
        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-reset-content-outcome-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedStatusCode": 205,
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "evidence": "captured status is 205 Reset Content while the outcome sentence says HTTP 200 absent",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;
        File.WriteAllText(manifestPath, manifestJson);
        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(repositoryRoot!, new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });
            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally { File.Delete(manifestPath); }
    }

                [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenStatusIs202ButOutcomeClaimsHttp200Absent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();
        repositoryRoot.Should().NotBeNull();
        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-accepted-outcome-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedStatusCode": 202,
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "evidence": "captured status is 202 Accepted while the outcome sentence says HTTP 200 absent",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;
        File.WriteAllText(manifestPath, manifestJson);
        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(repositoryRoot!, new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });
            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally { File.Delete(manifestPath); }
    }

[Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenStatusIs206ButOutcomeClaimsHttp200Absent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();
        repositoryRoot.Should().NotBeNull();
        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-partial-content-outcome-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedStatusCode": 206,
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "evidence": "captured status is 206 Partial Content while the outcome sentence says HTTP 200 absent",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;
        File.WriteAllText(manifestPath, manifestJson);
        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(repositoryRoot!, new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });
            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally { File.Delete(manifestPath); }
    }

[Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenStatusIs203ButOutcomeClaimsHttp200Absent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();
        repositoryRoot.Should().NotBeNull();
        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-non-authoritative-outcome-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedStatusCode": 203,
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "evidence": "captured status is 203 Non-Authoritative while the outcome sentence says HTTP 200 absent",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;
        File.WriteAllText(manifestPath, manifestJson);
        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(repositoryRoot!, new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });
            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally { File.Delete(manifestPath); }
    }

[Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenStatusIs304ButOutcomeClaimsHttp200Absent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();
        repositoryRoot.Should().NotBeNull();
        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-not-modified-outcome-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedStatusCode": 304,
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "evidence": "captured status is 304 Not Modified while the outcome sentence says HTTP 200 absent",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;
        File.WriteAllText(manifestPath, manifestJson);
        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(repositoryRoot!, new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });
            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally { File.Delete(manifestPath); }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenStatusIs204ButOutcomeClaimsHttp200Absent()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-no-content-outcome-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 204,
                                        "evidence": "captured status is 204 No Content while the outcome sentence says HTTP 200 absent",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeOnServerError()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "list-server-error",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs?limit=200",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 503",
                                        "observedStatusCode": 503,
                                        "evidence": "run list unavailable",
                                        "foreignRunIdVisible": false,
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_PassesDenyStatusProbeWhenManifestOmitsStatusCodeButObservedOutcomeIs404()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "deny-status-copy-only",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-get",
                                        "path": "/v1/architecture/review/aaaaaaaa-1111-1111-1111-111111111111",
                                        "expectedOutcome": "deny-status",
                                        "observedOutcome": "HTTP 404",
                                        "evidence": "fixture captured deny outcome without persisting status code",
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Pass);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_FailsDenyStatusProbeWhenManifestStatusCodeDisagreesWithObservedHttp200Outcome()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "deny-status-field-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-get",
                                        "path": "/v1/architecture/review/aaaaaaaa-1111-1111-1111-111111111111",
                                        "expectedOutcome": "deny-status",
                                        "observedOutcome": "HTTP 200",
                                        "observedStatusCode": 404,
                                        "evidence": "manifest status code disagrees with captured HTTP outcome text",
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenManifestStatusCodeDisagreesWithObservedHttp404Outcome()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "exclude-status-field-mismatch",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 404; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "manifest status code disagrees with captured HTTP outcome text",
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_FailsDenyStatusProbeWhenManifestMarksSkipButObservedStatusIsUnexpectedSuccess()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "deny-skip-verdict-with-200",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-get",
                                        "path": "/v1/architecture/review/aaaaaaaa-1111-1111-1111-111111111111",
                                        "expectedOutcome": "deny-status",
                                        "observedOutcome": "HTTP 200",
                                        "observedStatusCode": 200,
                                        "evidence": "manifest skip disagrees with captured cross-tenant success",
                                        "verdict": "skip"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenEvidenceJsonClaimsMorePagesWithoutFlag()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "truncated-list-evidence",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "{\"items\":[],\"hasMore\":true}",
                                        "foreignRunIdVisible": false
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_FailsExcludeRunIdProbeWhenEvidenceListContainsPrimaryRunIdDespiteAbsentOutcome()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "captured-list-still-contains-run",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "{\"items\":[{\"runId\":\"aaaaaaaa-1111-1111-1111-111111111111\"}],\"hasMore\":false}",
                                        "foreignRunIdVisible": false
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenLaterEmbeddedJsonClaimsMorePagesAfterHasMoreFalse()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "two-embedded-list-payloads",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "page1 {\"items\":[],\"hasMore\":false} page2 {\"items\":[],\"hasMore\":true}",
                                        "foreignRunIdVisible": false
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenDecorativeJsonPrecedesTruncatedListEvidence()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "decorative-json-then-truncated-list",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "note: use {\"items\":[]} shape then {\"items\":[],\"hasMore\":true}",
                                        "foreignRunIdVisible": false
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdWhenProseEvidenceCitesPrimaryRunIdWithoutScannableJson()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "prose-primary-run-id-without-json",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "operator note: saw aaaaaaaa-1111-1111-1111-111111111111 in logs",
                                        "foreignRunIdVisible": false
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }
    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenProsePrefixedEvidenceJsonClaimsMorePagesWithoutFlag()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "truncated-list-evidence-prose",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "Captured body: {\"items\":[],\"hasMore\":true}",
                                        "foreignRunIdVisible": false
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_SkipsExcludeRunIdProbeWhenManifestMarksRunListClaimsMorePages()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "truncated-list",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-list",
                                        "path": "/v1/runs",
                                        "expectedOutcome": "exclude-run-id",
                                        "observedOutcome": "HTTP 200; foreign runId absent",
                                        "observedStatusCode": 200,
                                        "evidence": "hasMore without nextCursor",
                                        "foreignRunIdVisible": false,
                                        "runListPayloadScannable": true,
                                        "runListClaimsMorePages": true
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Skip);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public void RunOffline_IgnoresManifestPassVerdictWhenObservedStatusIsUnexpectedSuccess()
    {
        string? repositoryRoot = CliRepositoryRootResolver.TryResolveRepositoryRoot();

        repositoryRoot.Should().NotBeNull();

        string manifestPath = Path.Combine(Path.GetTempPath(), $"tenant-isolation-manifest-{Guid.NewGuid():N}.json");
        string manifestJson = """
                              {
                                "schemaVersion": 1,
                                "primaryRunId": "aaaaaaaa-1111-1111-1111-111111111111",
                                "scenarios": [
                                  {
                                    "name": "manifest-lies",
                                    "probes": [
                                      {
                                        "name": "cross-tenant-run-get",
                                        "path": "/v1/architecture/review/aaaaaaaa-1111-1111-1111-111111111111",
                                        "expectedOutcome": "deny-status",
                                        "observedOutcome": "HTTP 200",
                                        "observedStatusCode": 200,
                                        "evidence": "manifest claims pass on unexpected 200",
                                        "verdict": "pass"
                                      }
                                    ]
                                  }
                                ]
                              }
                              """;

        File.WriteAllText(manifestPath, manifestJson);

        try
        {
            TenantIsolationNegativeTestRunner runner = new();
            TenantIsolationNegativeTestReport report = runner.RunOffline(
                repositoryRoot!,
                new TenantIsolationNegativeTestOptions { ManifestPath = manifestPath });

            report.Probes.Should().ContainSingle();
            report.Probes[0].Verdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
            report.OverallVerdict.Should().Be(TenantIsolationNegativeTestVerdict.Fail);
        }
        finally
        {
            File.Delete(manifestPath);
        }
    }

    [Fact]
    public async Task RunLiveAsync_FailsWhenRunIdAddsARouteSegment()
    {
        const string poisonedRunId = "aaaaaaaa-1111-1111-1111-111111111111/roi";
        string poisonedPath = "/v1/architecture/review/" + poisonedRunId;
        StubHandler handler = new()
        {
            OnRequest = req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                string? tenant = req.Headers.TryGetValues("X-Tenant-Id", out IEnumerable<string>? values)
                    ? values.FirstOrDefault()
                    : null;

                if (string.Equals(tenant, "44444444-4444-4444-4444-444444444444", StringComparison.OrdinalIgnoreCase))
                {

                    if (string.Equals(path, "/v1/runs", StringComparison.Ordinal))
                    {
                        return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
                        {
                            items = Array.Empty<object>(),
                            hasMore = false,
                        }));
                    }

                    return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { title = "Not found" }));
                }

                if (string.Equals(path, poisonedPath, StringComparison.Ordinal))
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { run = new { runId = RunId } }));

                return Task.FromResult(JsonResponse(HttpStatusCode.NotFound, new { }));
            },
        };

        using HttpClient primaryClient = CreateClient(handler);
        using HttpClient alternateClient = CreateClient(handler);
        CliScopeHeaders.ApplyExplicit(
            alternateClient,
            "44444444-4444-4444-4444-444444444444",
            "55555555-5555-5555-5555-555555555555",
            "66666666-6666-6666-6666-666666666666");

        TenantIsolationNegativeTestRunner runner = new();
        TenantIsolationNegativeTestReport report = await runner.RunLiveAsync(
            Directory.GetCurrentDirectory(),
            primaryClient,
            alternateClient,
            new TenantIsolationNegativeTestOptions { RunId = poisonedRunId });

        report.OverallVerdict.Should().Be(
            TenantIsolationNegativeTestVerdict.Fail,
            "a run id with an extra path segment must not pass by reading a different route");
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        public required Func<HttpRequestMessage, Task<HttpResponseMessage>> OnRequest { get; init; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return OnRequest(request);
        }
    }

    private static HttpClient CreateClient(StubHandler handler)
    {
        HttpClient client = new(handler) { BaseAddress = new Uri(BaseUrl + "/") };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        CliScopeHeaders.ApplyExplicit(
            client,
            "11111111-1111-1111-1111-111111111111",
            "22222222-2222-2222-2222-222222222222",
            "33333333-3333-3333-3333-333333333333");

        return client;
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, object payload)
    {
        HttpResponseMessage response = new(statusCode)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload)),
        };

        response.Headers.TryAddWithoutValidation("X-Correlation-ID", Guid.NewGuid().ToString("D"));

        return response;
    }

    private static int? ParseTakeQueryValue(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return null;

        foreach (string segment in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = segment.Split('=', 2);

            if (parts.Length != 2)
                continue;

            if (!string.Equals(parts[0], "take", StringComparison.OrdinalIgnoreCase))
                continue;

            if (int.TryParse(Uri.UnescapeDataString(parts[1]), out int take))
                return take;
        }

        return null;
    }
}
