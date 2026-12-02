using System.Net;
using System.Text;

using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TrialSmokeEvidenceRegressionTests
{
    [Fact]
    public async Task Null_deltas_response_does_not_produce_a_passing_smoke_report()
    {
        TrialSmokeReport report = await RunAsync(
            """{"tenantId":"tenant-from-registration"}""", "null");

        Assert.False(report.AllPassed);
        TrialSmokeStepResult step = Assert.Single(report.Steps, result => result.Name == "pilot-run-deltas");
        Assert.False(step.Passed);
        Assert.NotNull(step.FailureHint);
    }

    [Fact]
    public async Task A_deltas_object_can_report_an_unavailable_timing_measurement()
    {
        TrialSmokeReport report = await RunAsync(
            """{"tenantId":"tenant-from-registration"}""",
            """{"timeToCommittedManifestTotalSeconds":null}""");

        Assert.True(report.AllPassed);
        TrialSmokeStepResult step = Assert.Single(report.Steps, result => result.Name == "pilot-run-deltas");
        Assert.Contains("timeToCommittedManifestTotalSeconds=<null>", step.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Invalid_registration_json_keeps_the_response_correlation_id()
    {
        TrialSmokeReport report = await RunAsync("{", "null");

        Assert.False(report.AllPassed);
        Assert.Equal("register", Assert.Single(report.Steps).Name);
        Assert.Equal("registration-trace-abc", report.RegistrationCorrelationId);
        Assert.Contains("correlation=registration-trace-abc",
            TrialSmokeOneLineSummaryFormatter.Format(report, "https://example.test"), StringComparison.Ordinal);
    }

    private static async Task<TrialSmokeReport> RunAsync(string registrationBody, string deltasBody)
    {
        using HttpClient http = new(new EvidenceHandler(registrationBody, deltasBody))
        {
            BaseAddress = new Uri("https://example.test"),
        };
        return await new TrialSmokeRunner(http).RunAsync(new TrialSmokeCommandOptions
        {
            OrganizationName = "Local fixture",
            AdminEmail = "smoke@example.test",
        });
    }

    private sealed class EvidenceHandler(string registrationBody, string deltasBody) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = request.RequestUri?.AbsolutePath switch
            {
                "/v1/register" => Json(HttpStatusCode.Created, registrationBody),
                "/v1/tenant/trial-status" => Json(HttpStatusCode.OK, """{"status":"Trial","trialWelcomeRunId":"run-a"}"""),
                "/v1/pilots/runs/run-a/pilot-run-deltas" => Json(HttpStatusCode.OK, deltasBody),
                _ => throw new InvalidOperationException($"Unexpected fixture path: {request.RequestUri}"),
            };

            if (response.StatusCode == HttpStatusCode.Created)
                response.Headers.Add("X-Correlation-ID", "registration-trace-abc");

            return Task.FromResult(response);
        }

        private static HttpResponseMessage Json(HttpStatusCode code, string body) =>
            new(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
