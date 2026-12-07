using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathRoutingGuardTests
{
    [Fact]
    public void EnsureAllowedProvenance_allows_DerivedFact_and_HumanAssertion()
    {
        Action derived = () => SecurityEvidencePathRoutingGuard.EnsureAllowedProvenance(ProvenanceKind.DerivedFact);
        Action human = () => SecurityEvidencePathRoutingGuard.EnsureAllowedProvenance(ProvenanceKind.HumanAssertion);

        derived.Should().NotThrow();
        human.Should().NotThrow();
    }

    [Theory]
    [InlineData(ProvenanceKind.AiInference)]
    [InlineData(ProvenanceKind.DeterministicInference)]
    [InlineData(ProvenanceKind.ObservedFact)]
    public void EnsureAllowedProvenance_rejects_disallowed_kinds(ProvenanceKind kind)
    {
        Action act = () => SecurityEvidencePathRoutingGuard.EnsureAllowedProvenance(kind);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"*{kind}*");
    }

    [Fact]
    public void EnsureSeparationOfDuties_rejects_remediator_equal_verification_owner()
    {
        IReadOnlyList<SecurityEvidencePathRoutingRecord> rows =
        [
            CreateRow(SecurityEvidencePathRoutingRole.Remediator, "alice@contoso.com"),
            CreateRow(SecurityEvidencePathRoutingRole.VerificationOwner, " alice@contoso.com "),
        ];

        Action act = () => SecurityEvidencePathRoutingGuard.EnsureSeparationOfDuties(rows);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*remediator cannot equal verification owner*");
    }

    [Fact]
    public void EnsureSeparationOfDuties_rejects_remediator_equal_required_approval()
    {
        IReadOnlyList<SecurityEvidencePathRoutingRecord> rows =
        [
            CreateRow(SecurityEvidencePathRoutingRole.Remediator, "bob@contoso.com"),
            CreateRow(SecurityEvidencePathRoutingRole.RequiredApproval, "BOB@contoso.com"),
        ];

        Action act = () => SecurityEvidencePathRoutingGuard.EnsureSeparationOfDuties(rows);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*remediator cannot equal required approval*");
    }

    [Fact]
    public void EnsureSeparationOfDuties_allows_distinct_principals()
    {
        IReadOnlyList<SecurityEvidencePathRoutingRecord> rows =
        [
            CreateRow(SecurityEvidencePathRoutingRole.Remediator, "alice@contoso.com"),
            CreateRow(SecurityEvidencePathRoutingRole.VerificationOwner, "verify@contoso.com"),
            CreateRow(SecurityEvidencePathRoutingRole.RequiredApproval, "approve@contoso.com"),
        ];

        Action act = () => SecurityEvidencePathRoutingGuard.EnsureSeparationOfDuties(rows);

        act.Should().NotThrow();
    }

    private static SecurityEvidencePathRoutingRecord CreateRow(
        SecurityEvidencePathRoutingRole role,
        string principalId) =>
        new()
        {
            RoutingRowId = Guid.NewGuid(),
            PathId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            TenantId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Role = role,
            PrincipalId = principalId,
        };
}
