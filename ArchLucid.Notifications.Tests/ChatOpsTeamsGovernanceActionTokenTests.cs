using ArchLucid.Notifications;

using FluentAssertions;

namespace ArchLucid.Notifications.Tests;

[Trait("Category", "Unit")]
public sealed class ChatOpsTeamsGovernanceActionTokenTests
{
    private const string Secret = "teams-signing-secret-test";

    [Fact]
    public void TryCreate_and_TryValidate_round_trip_action_claims()
    {
        FakeClock clock = new(DateTimeOffset.UtcNow);
        string approvalRequestId = "apr-teams-1";

        bool created = ChatOpsTeamsGovernanceActionToken.TryCreate(
            Secret,
            ChatOpsTeamsGovernanceActionKinds.RequestChanges,
            approvalRequestId,
            clock,
            out string token);

        created.Should().BeTrue();
        token.Should().NotBeNullOrWhiteSpace();

        bool valid = ChatOpsTeamsGovernanceActionToken.TryValidate(
            Secret,
            token,
            clock,
            out ChatOpsTeamsGovernanceActionClaims claims);

        valid.Should().BeTrue();
        claims.ApprovalRequestId.Should().Be(approvalRequestId);
        claims.Action.Should().Be(ChatOpsTeamsGovernanceActionKinds.RequestChanges);
    }

    [Fact]
    public void TryValidate_rejects_expired_token()
    {
        FakeClock issuedAt = new(DateTimeOffset.UtcNow);
        ChatOpsTeamsGovernanceActionToken.TryCreate(
            Secret,
            ChatOpsTeamsGovernanceActionKinds.Approve,
            "apr-expired",
            issuedAt,
            out string token)
            .Should()
            .BeTrue();

        FakeClock afterExpiry = new(issuedAt.GetUtcNow().AddMinutes(10));

        bool valid = ChatOpsTeamsGovernanceActionToken.TryValidate(
            Secret,
            token,
            afterExpiry,
            out ChatOpsTeamsGovernanceActionClaims _);

        valid.Should().BeFalse();
    }

    [Fact]
    public void TryCreate_fails_when_signing_secret_missing()
    {
        bool created = ChatOpsTeamsGovernanceActionToken.TryCreate(
            " ",
            ChatOpsTeamsGovernanceActionKinds.Approve,
            "apr-1",
            TimeProvider.System,
            out string _);

        created.Should().BeFalse();
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}