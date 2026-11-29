using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.Artifacts;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Persistence.Artifacts;

[Trait("Category", "Unit")]
public sealed class ArtifactBundleDeserializationTests
{
    [Fact]
    public void Deserialize_null_artifacts_yields_empty_list_not_null()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "bundleId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "runId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "manifestId": "ffffffff-ffff-ffff-ffff-ffffffffffff",
              "createdUtc": "2026-10-29T12:00:00Z",
              "artifacts": null
            }
            """;

        ArtifactBundle? bundle =
            JsonSerializer.Deserialize<ArtifactBundle>(json, ContractJson.CamelCaseCompact);

        bundle.Should().NotBeNull();
        bundle!.Artifacts.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_trace_yields_empty_trace_not_null()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "bundleId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "runId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "manifestId": "ffffffff-ffff-ffff-ffff-ffffffffffff",
              "createdUtc": "2026-10-29T12:00:00Z",
              "trace": null
            }
            """;

        ArtifactBundle? bundle =
            JsonSerializer.Deserialize<ArtifactBundle>(json, ContractJson.CamelCaseCompact);

        bundle.Should().NotBeNull();
        bundle!.Trace.Should().NotBeNull();
        bundle.Trace.GeneratorsUsed.Should().NotBeNull().And.BeEmpty();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void Deserialize_status_accepts_only_defined_status_ordinals(int ordinal, bool isValid)
    {
        string json = $$"""
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "bundleId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
              "runId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
              "manifestId": "ffffffff-ffff-ffff-ffff-ffffffffffff",
              "createdUtc": "2026-10-29T12:00:00Z",
              "status": {{ordinal}},
              "artifacts": []
            }
            """;

        if (!isValid)
        {
            Action deserialize = () => JsonSerializer.Deserialize<ArtifactBundle>(json, ContractJson.CamelCaseCompact);

            deserialize.Should().Throw<JsonException>().WithMessage("*Undefined ArtifactBundleStatus value*");
            return;
        }

        ArtifactBundle? bundle =
            JsonSerializer.Deserialize<ArtifactBundle>(json, ContractJson.CamelCaseCompact);

        bundle.Should().NotBeNull();
        bundle!.Status.Should().Be(ArtifactBundleStatus.Available);
    }
}
