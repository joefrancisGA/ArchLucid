using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Admin;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class AdminContractListDeserializationTests
{
    private static readonly Guid InvitationId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid TenantId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid ProjectId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static readonly DateTimeOffset CreatedUtc = DateTimeOffset.Parse(
        "2026-07-19T15:04:05Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private static readonly DateTimeOffset ExpiresUtc = DateTimeOffset.Parse(
        "2026-08-19T15:04:05Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private const string PopulatedInvitationsJson = """
        {
          "invitations": [
            {
              "id": "11111111-1111-1111-1111-111111111111",
              "email": "ada@northwind.example",
              "appRole": "Reviewer",
              "status": "Pending",
              "tenantName": "Northwind",
              "workspaceId": "22222222-2222-2222-2222-222222222222",
              "invitedByActorId": "actor-1",
              "message": "Welcome",
              "createdUtc": "2026-07-19T15:04:05Z",
              "expiresUtc": "2026-08-19T15:04:05Z",
              "acceptPath": "/auth/invite?token=abc"
            }
          ]
        }
        """;

    private const string PopulatedTenantHealthJson = """
        {
          "items": [
            {
              "tenantId": "33333333-3333-3333-3333-333333333333",
              "workspaceId": "22222222-2222-2222-2222-222222222222",
              "projectId": "44444444-4444-4444-4444-444444444444",
              "engagementScore": 0.8,
              "governanceScore": 0.4,
              "pilotFunnelStage": "Pilot",
              "runsLast7d": 3,
              "commitsLast7d": 1,
              "lastActivityUtc": "2026-07-19T15:04:05Z"
            }
          ]
        }
        """;

    private const string PopulatedRagHealthJson = """
        {
          "embeddingModelId": "text-embedding-3-large",
          "corpora": [
            {
              "corpusKind": "Evidence",
              "chunkCount": 12,
              "lastIndexedUtc": "2026-07-19T15:04:05Z",
              "embeddingDimension": 3072,
              "isStale": true
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_invitations_yields_empty_list_not_null()
    {
        const string json = """
            {
              "invitations": null
            }
            """;

        UserInvitationListResponse? result =
            JsonSerializer.Deserialize<UserInvitationListResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Invitations.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_tenant_health_items_yields_empty_list_not_null()
    {
        const string json = """
            {
              "items": null
            }
            """;

        AdminTenantHealthListResponse? result =
            JsonSerializer.Deserialize<AdminTenantHealthListResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Items.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_rag_corpora_yields_empty_list_not_null()
    {
        const string json = """
            {
              "corpora": null
            }
            """;

        AdminRagHealthResponse? result =
            JsonSerializer.Deserialize<AdminRagHealthResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.Corpora.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_admin_lists_keep_empty_defaults()
    {
        const string json = "{}";

        UserInvitationListResponse? invitations =
            JsonSerializer.Deserialize<UserInvitationListResponse>(json, ContractJson.Default);
        AdminTenantHealthListResponse? health =
            JsonSerializer.Deserialize<AdminTenantHealthListResponse>(json, ContractJson.Default);
        AdminRagHealthResponse? rag =
            JsonSerializer.Deserialize<AdminRagHealthResponse>(json, ContractJson.Default);

        invitations.Should().NotBeNull();
        health.Should().NotBeNull();
        rag.Should().NotBeNull();
        // Omitted properties never call setters, so the field initializers stay in place.
        invitations!.Invitations.Should().NotBeNull().And.BeEmpty();
        health!.Items.Should().NotBeNull().And.BeEmpty();
        rag!.EmbeddingModelId.Should().BeEmpty();
        rag.Corpora.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_populated_admin_lists()
    {
        UserInvitationListResponse? invitations =
            JsonSerializer.Deserialize<UserInvitationListResponse>(PopulatedInvitationsJson, ContractJson.Default);
        AdminTenantHealthListResponse? health =
            JsonSerializer.Deserialize<AdminTenantHealthListResponse>(PopulatedTenantHealthJson, ContractJson.Default);
        AdminRagHealthResponse? rag =
            JsonSerializer.Deserialize<AdminRagHealthResponse>(PopulatedRagHealthJson, ContractJson.Default);

        invitations.Should().NotBeNull();
        health.Should().NotBeNull();
        rag.Should().NotBeNull();

        UserInvitationListResponse? restoredInvitations = JsonSerializer.Deserialize<UserInvitationListResponse>(
            JsonSerializer.Serialize(invitations, ContractJson.Default),
            ContractJson.Default);
        AdminTenantHealthListResponse? restoredHealth = JsonSerializer.Deserialize<AdminTenantHealthListResponse>(
            JsonSerializer.Serialize(health, ContractJson.Default),
            ContractJson.Default);
        AdminRagHealthResponse? restoredRag = JsonSerializer.Deserialize<AdminRagHealthResponse>(
            JsonSerializer.Serialize(rag, ContractJson.Default),
            ContractJson.Default);

        restoredInvitations.Should().NotBeNull();
        restoredHealth.Should().NotBeNull();
        restoredRag.Should().NotBeNull();
        AssertPopulatedInvitation(restoredInvitations!.Invitations.Should().ContainSingle().Subject);
        AssertPopulatedHealth(restoredHealth!.Items.Should().ContainSingle().Subject);
        AssertPopulatedRag(restoredRag!);
    }

    private static void AssertPopulatedInvitation(UserInvitationResponse invitation)
    {
        invitation.Id.Should().Be(InvitationId);
        invitation.Email.Should().Be("ada@northwind.example");
        invitation.AppRole.Should().Be("Reviewer");
        invitation.Status.Should().Be("Pending");
        invitation.TenantName.Should().Be("Northwind");
        invitation.WorkspaceId.Should().Be(WorkspaceId);
        invitation.InvitedByActorId.Should().Be("actor-1");
        invitation.Message.Should().Be("Welcome");
        invitation.CreatedUtc.Should().Be(CreatedUtc);
        invitation.ExpiresUtc.Should().Be(ExpiresUtc);
        invitation.InvitationToken.Should().BeNull();
        invitation.AcceptPath.Should().Be("/auth/invite?token=abc");
        invitation.AcceptUrl.Should().BeNull();
    }

    private static void AssertPopulatedHealth(AdminTenantHealthSummaryItem item)
    {
        item.TenantId.Should().Be(TenantId);
        item.WorkspaceId.Should().Be(WorkspaceId);
        item.ProjectId.Should().Be(ProjectId);
        item.EngagementScore.Should().Be(0.8m);
        item.GovernanceScore.Should().Be(0.4m);
        item.PilotFunnelStage.Should().Be("Pilot");
        item.RunsLast7d.Should().Be(3);
        item.CommitsLast7d.Should().Be(1);
        item.LastActivityUtc.Should().Be(CreatedUtc);
    }

    private static void AssertPopulatedRag(AdminRagHealthResponse rag)
    {
        rag.EmbeddingModelId.Should().Be("text-embedding-3-large");
        AdminRagCorpusHealthItem corpus = rag.Corpora.Should().ContainSingle().Subject;
        corpus.CorpusKind.Should().Be("Evidence");
        corpus.ChunkCount.Should().Be(12);
        corpus.LastIndexedUtc.Should().Be(CreatedUtc);
        corpus.EmbeddingDimension.Should().Be(3072);
        corpus.IsStale.Should().BeTrue();
    }
}
