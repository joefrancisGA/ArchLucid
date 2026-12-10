using ArchLucid.Application.InfraEvidence.PilotIngress;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
[Trait("FND", "201")]
public sealed class PilotIngressCloseAuthorizationTests
{
    [Fact]
    public void Missing_pilot_decision_allows_close_legacy_instances()
    {
        PilotIngressCloseAuthorization.TryAuthorizeAutomaticClose(
            """{"passed":true,"failures":[]}""",
            out string? failure).Should().BeTrue();
        failure.Should().BeNull();
    }
}