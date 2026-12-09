using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackGovernanceDryRunResultDeserializationTests
{
    [Fact]
    public void Deserialize_null_collection_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "resolvedRunId": "run-1",
              "targetManifestId": null,
              "gateResult": { "blocked": false },
              "passedChecks": null,
              "failedChecks": null,
              "warnings": null
            }
            """;

        PolicyPackGovernanceDryRunResult result =
            JsonSerializer.Deserialize<PolicyPackGovernanceDryRunResult>(json, ContractJson.Default)!;

        result.PassedChecks.Should().NotBeNull().And.BeEmpty();
        result.FailedChecks.Should().NotBeNull().And.BeEmpty();
        result.Warnings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_check_lists_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "resolvedRunId": "run-99",
              "gateResult": {
                "blocked": true,
                "reason": "policy"
              }
            }
            """;

        PolicyPackGovernanceDryRunResult result =
            JsonSerializer.Deserialize<PolicyPackGovernanceDryRunResult>(json, ContractJson.Default)!;

        result.PassedChecks.Should().NotBeNull().And.BeEmpty();
        result.FailedChecks.Should().NotBeNull().And.BeEmpty();
        result.Warnings.Should().NotBeNull().And.BeEmpty();
        result.ResolvedRunId.Should().Be("run-99");
    }

    [Fact]
    public void Deserialize_populated_check_lists_preserves_gate_outcome_strings()
    {
        const string json = """
            {
              "resolvedRunId": "run-100",
              "gateResult": { "blocked": false },
              "passedChecks": [ "tenant-scope-pack" ],
              "failedChecks": [ "blocking-severity" ],
              "warnings": [ "advisory-only rule" ]
            }
            """;

        PolicyPackGovernanceDryRunResult result =
            JsonSerializer.Deserialize<PolicyPackGovernanceDryRunResult>(json, ContractJson.Default)!;

        result.PassedChecks.Should().ContainSingle().Which.Should().Be("tenant-scope-pack");
        result.FailedChecks.Should().ContainSingle();
        result.Warnings.Should().ContainSingle().Which.Should().Contain("advisory");
    }
}
