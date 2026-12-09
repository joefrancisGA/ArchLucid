using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityAssetAssertionDeclaredInfluenceGuardTests
{
    [Fact]
    public void TryValidateAiInfluenceTarget_ignores_non_influence_evidence()
    {
        bool valid = SecurityAssetAssertionDeclaredInfluenceGuard.TryValidateAiInfluenceTarget(
            "ticket-123",
            null,
            out string? error);

        valid.Should().BeTrue();
        error.Should().BeNull();
    }

    [Fact]
    public void TryValidateAiInfluenceTarget_rejects_missing_resource_type()
    {
        bool valid = SecurityAssetAssertionDeclaredInfluenceGuard.TryValidateAiInfluenceTarget(
            AiDeclaredInfluenceEvidenceReference.Format("corpus"),
            null,
            out string? error);

        valid.Should().BeFalse();
        error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void TryValidateAiInfluenceTarget_rejects_non_ai_workload_type()
    {
        bool valid = SecurityAssetAssertionDeclaredInfluenceGuard.TryValidateAiInfluenceTarget(
            AiDeclaredInfluenceEvidenceReference.Format("corpus"),
            "Microsoft.Storage/storageAccounts",
            out string? error);

        valid.Should().BeFalse();
        error.Should().Contain("AI workload");
    }

    [Fact]
    public void TryValidateAiInfluenceTarget_accepts_cognitive_services()
    {
        bool valid = SecurityAssetAssertionDeclaredInfluenceGuard.TryValidateAiInfluenceTarget(
            AiDeclaredInfluenceEvidenceReference.Format("corpus"),
            "Microsoft.CognitiveServices/accounts",
            out string? error);

        valid.Should().BeTrue();
        error.Should().BeNull();
    }
}