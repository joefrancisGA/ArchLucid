using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceApprovalRequestDeserializationTests
{
    [Fact]
    public void Deserialize_null_status_yields_draft_not_null()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "status": null
            }
            """;

        GovernanceApprovalRequest? request =
            JsonSerializer.Deserialize<GovernanceApprovalRequest>(json, ContractJson.CamelCaseCompact);

        request.Should().NotBeNull();
        request!.Status.Should().Be(GovernanceApprovalStatus.Draft);
    }

    [Fact]
    public void Deserialize_null_run_id_yields_empty_string_not_null()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "runId": null
            }
            """;

        GovernanceApprovalRequest? request =
            JsonSerializer.Deserialize<GovernanceApprovalRequest>(json, ContractJson.CamelCaseCompact);

        request.Should().NotBeNull();
        request!.RunId.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_null_approval_request_id_mints_non_empty_id()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "approvalRequestId": null
            }
            """;

        GovernanceApprovalRequest? request =
            JsonSerializer.Deserialize<GovernanceApprovalRequest>(json, ContractJson.CamelCaseCompact);

        request.Should().NotBeNull();
        request!.ApprovalRequestId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Deserialize_null_status_with_default_serializer_yields_draft_not_null()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "status": null
            }
            """;

        GovernanceApprovalRequest? request =
            JsonSerializer.Deserialize<GovernanceApprovalRequest>(json, ContractJson.Default);

        request.Should().NotBeNull();
        request!.Status.Should().Be(GovernanceApprovalStatus.Draft);
    }

    [Fact]
    public void Deserialize_null_run_id_with_default_serializer_yields_empty_string_not_null()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "runId": null
            }
            """;

        GovernanceApprovalRequest? request =
            JsonSerializer.Deserialize<GovernanceApprovalRequest>(json, ContractJson.Default);

        request.Should().NotBeNull();
        request!.RunId.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_submitted_promotion_preserves_environment_slots_and_requested_by()
    {
        const string json = """
            {
              "tenantId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "workspaceId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "projectId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
              "approvalRequestId": "req-100",
              "runId": "run-42",
              "manifestVersion": "2026.02.01",
              "sourceEnvironment": "staging",
              "targetEnvironment": "production",
              "status": "Submitted",
              "requestedBy": "operator@contoso.com",
              "requestedUtc": "2026-02-01T15:30:00Z"
            }
            """;

        GovernanceApprovalRequest? request =
            JsonSerializer.Deserialize<GovernanceApprovalRequest>(json, ContractJson.Default);

        request.Should().NotBeNull();
        request!.Status.Should().Be(GovernanceApprovalStatus.Submitted);
        request.SourceEnvironment.Should().Be("staging");
        request.TargetEnvironment.Should().Be("production");
        request.RequestedBy.Should().Be("operator@contoso.com");
    }
}