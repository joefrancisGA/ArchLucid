using ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.NsgChangeRemediation;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class RemediationVerificationCloseAuthorizationTests
{
    [Fact]
    public void TryAuthorizeAutomaticClose_blocks_when_nsg_session_containment_denies()
    {
        string json =
            """
            {"passed":true,"nsgSessionContainmentClosureDecision":{"automaticClosureAllowed":false,"denialCode":"nsg-session-containment-unknown","operatorMessage":"Session containment is unknown; do not close the containment finding."}}
            """;

        bool authorized = RemediationVerificationCloseAuthorization.TryAuthorizeAutomaticClose(json, out string? failure);

        authorized.Should().BeFalse();
        failure.Should().Contain("Session containment is unknown");
    }
}