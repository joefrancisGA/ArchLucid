using ArchLucid.Application.Governance;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceControlObservationMapperTests
{
    [Fact]
    public void Maps_supported_and_not_supported_outcomes_to_single_boolean()
    {
        ConditionalRiskAcceptanceControlObservationMapper.FromEvaluation(new AuditControlEvaluationRecord
        {
            Outcome = AuditEvaluationOutcome.TechnicallySupported,
        }).Should().ContainSingle().Which.Should().BeTrue();

        ConditionalRiskAcceptanceControlObservationMapper.FromEvaluation(new AuditControlEvaluationRecord
        {
            Outcome = AuditEvaluationOutcome.TechnicallyNotSupported,
        }).Should().ContainSingle().Which.Should().BeFalse();
    }
}