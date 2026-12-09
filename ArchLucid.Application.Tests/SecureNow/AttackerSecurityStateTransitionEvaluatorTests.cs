using ArchLucid.Application.SecureNow;
using ArchLucid.Contracts.SecureNow;

using FluentAssertions;

namespace ArchLucid.Application.Tests.SecureNow;

[Trait("Category", "Unit")]
public sealed class AttackerSecurityStateTransitionEvaluatorTests
{
    [Fact]
    public void Evaluate_blocks_transition_without_evidence_and_capabilities()
    {
        SecurityStateTransitionRequest request = new()
        {
            FromState = new AttackerSecurityStateSnapshot
            {
                PrincipalId = "principal-1",
                TenantScope = "tenant-a",
                EffectiveCapabilities = ["read"],
            },
            TransitionKind = "assume-role",
            TargetResourceId = "/subscriptions/1",
            RequiredCapabilities = ["read", "write"],
            EvidenceReferenceIds = [],
        };

        SecurityStateTransitionVerdict verdict =
            AttackerSecurityStateTransitionEvaluator.Evaluate(request, DateTimeOffset.UtcNow);

        verdict.Supported.Should().BeFalse();
        verdict.BlockingReasons.Should().Contain("transition_evidence_absent");
        verdict.BlockingReasons.Should().Contain("missing_capability:write");
    }
}