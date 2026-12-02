using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using FluentAssertions;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class TrustPublishGateTests
{
    private readonly TrustPublishGate _gate = new();

    [Fact]
    public void Decide_keeps_intact_citations_visible_but_does_not_publish_without_independent_proof()
    {
        SpecialistReviewFinding passed = CreateFinding("ok", "Integrity ok");
        SpecialistReviewFinding failed = CreateFinding("bad", "Integrity bad");

        TrustPublishDecision decision = _gate.Decide(
            [passed, failed],
            [],
            [
                new EvidenceValidationResult
                {
                    FindingId = "ok",
                    OverallPassedIntegrity = true,
                    SemanticAssessment = SemanticSupportAssessment.Supports,
                },
                new EvidenceValidationResult
                {
                    FindingId = "bad",
                    OverallPassedIntegrity = false,
                },
            ],
            []);

        decision.PublishableFindings.Should().BeEmpty();
        decision.IntegrityPassedFindingIds.Should().Contain("ok");
        decision.IntegrityPassedFindingIds.Should().NotContain("bad");
    }

    [Fact]
    public void Decide_excludes_cloud_recommendation_without_assumption_when_blocked()
    {
        ArchitectureRecommendation recommendation = new()
        {
            RecommendationId = "rec-1",
            Problem = "Use managed identity",
            Evidence = "Security guidance.",
            AffectedRequirementOrQualityAttribute = "Security",
            ConsequenceOfInaction = "Risk remains.",
            ProposedChange = "Deploy on Azure App Service.",
            ValidationMethod = "Review.",
        };

        MustNotFailViolation violation = new()
        {
            Class = MustNotFailClass.UnlabeledCloudSpecificRecommendation,
            Message = "Recommendation 'Use managed identity' mentions a cloud provider without an explicit assumption note.",
            Blocked = true,
            RecommendationId = "rec-1",
        };

        TrustPublishDecision decision = _gate.Decide(
            [],
            [recommendation],
            [],
            [violation]);

        decision.PublishableRecommendations.Should().BeEmpty();
        decision.BlockReasons.Should().NotBeEmpty();
    }

    [Fact]
    public void Decide_blocks_publish_when_hard_violation_remains_with_publishable_findings()
    {
        SpecialistReviewFinding publishable = CreateFinding("ok", "Integrity ok");

        TrustPublishDecision decision = _gate.Decide(
            [publishable],
            [],
            [AttachVerifiedNetworkClaim(publishable)],
            [
                new MustNotFailViolation
                {
                    Class = MustNotFailClass.UnlabeledCloudSpecificRecommendation,
                    Message = "Hard policy violation.",
                    Blocked = true,
                },
            ]);

        decision.PublishableFindings.Should().ContainSingle();
        decision.PublishBlocked.Should().BeTrue();
    }

    [Fact]
    public void Decide_does_not_infer_blocked_finding_from_violation_message_without_finding_id()
    {
        SpecialistReviewFinding finding = CreateFinding("ok", "Integrity ok");

        TrustPublishDecision decision = _gate.Decide(
            [finding],
            [],
            [AttachVerifiedNetworkClaim(finding)],
            [
                new MustNotFailViolation
                {
                    Class = MustNotFailClass.FabricatedCitation,
                    Message = "Finding 'Integrity ok' cites an invalid artifact id.",
                    Blocked = true,
                },
            ]);

        decision.PublishableFindings.Should().ContainSingle(f => f.FindingId == "ok");
        decision.PublishBlocked.Should().BeTrue();
    }

    [Fact]
    public void Decide_does_not_infer_blocked_recommendation_from_violation_message_without_recommendation_id()
    {
        ArchitectureRecommendation recommendation = new()
        {
            RecommendationId = "rec-1",
            Problem = "Use managed identity",
            Evidence = "Security guidance.",
            AffectedRequirementOrQualityAttribute = "Security",
            ConsequenceOfInaction = "Risk remains.",
            ProposedChange = "Deploy on Azure App Service.",
            ValidationMethod = "Review.",
        };

        TrustPublishDecision decision = _gate.Decide(
            [],
            [recommendation],
            [],
            [
                new MustNotFailViolation
                {
                    Class = MustNotFailClass.UnlabeledCloudSpecificRecommendation,
                    Message =
                        "Recommendation 'Use managed identity' mentions a cloud provider without an explicit assumption note.",
                    Blocked = true,
                },
            ]);

        decision.PublishableRecommendations.Should().ContainSingle(r => r.RecommendationId == "rec-1");
        decision.PublishBlocked.Should().BeTrue();
    }

    [Fact]
    public void Decide_excludes_finding_when_violation_carries_finding_id()
    {
        SpecialistReviewFinding finding = CreateFinding("blocked-finding", "Fabricated evidence");

        TrustPublishDecision decision = _gate.Decide(
            [finding],
            [],
            [AttachVerifiedNetworkClaim(finding)],
            [
                new MustNotFailViolation
                {
                    Class = MustNotFailClass.FabricatedCitation,
                    Message = "Hard policy violation.",
                    Blocked = true,
                    FindingId = "blocked-finding",
                },
            ]);

        decision.PublishableFindings.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SemanticSupportAssessment.DoesNotEstablish)]
    [InlineData(SemanticSupportAssessment.Contradicts)]
    [InlineData(SemanticSupportAssessment.PartiallySupports)]
    public void Intact_citations_without_full_claim_support_cannot_authorize_publication(SemanticSupportAssessment? assessment)
    {
        var finding = CreateFinding("f", "All endpoints use private links");
        finding.Confidence = 1;
        var validation = new EvidenceValidationResult
        {
            FindingId = "f", OverallPassedIntegrity = true, SemanticAssessment = assessment,
        };
        var decision = _gate.Decide([finding], [], [validation], []);

        decision.IntegrityPassedFindingIds.Should().Contain("f");
        decision.PublishableFindings.Should().BeEmpty();
    }

    [Fact]
    public void Proof_for_the_wrong_resource_or_mixed_claims_cannot_publish()
    {
        SpecialistReviewFinding finding = CreateFinding("typed", "Candidate inventory fact");
        EvidenceValidationResult validation = AttachVerifiedNetworkClaim(finding);

        _gate.Decide([finding], [], [validation], []).PublishableFindings.Should().ContainSingle();

        Guid? matchingResource = finding.PublicNetworkAccessDisabledResourceId;
        finding.PublicNetworkAccessDisabledResourceId = Guid.NewGuid();
        _gate.Decide([finding], [], [validation], []).PublishableFindings.Should().BeEmpty();

        finding.PublicNetworkAccessDisabledResourceId = matchingResource;
        finding.StorageMinimumTls12ResourceId = Guid.Empty;
        _gate.Decide([finding], [], [validation], []).PublishableFindings.Should().BeEmpty();
    }

    private static EvidenceValidationResult AttachVerifiedNetworkClaim(SpecialistReviewFinding finding)
    {
        Guid resourceId = Guid.NewGuid();
        finding.PublicNetworkAccessDisabledResourceId = resourceId;
        return new EvidenceValidationResult
        {
            FindingId = finding.FindingId,
            OverallPassedIntegrity = true,
            PublicNetworkAccess = new(resourceId, PublicNetworkAccessVerificationOutcome.Verified,
                Guid.NewGuid(), DateTime.UtcNow),
        };
    }

    private static SpecialistReviewFinding CreateFinding(string id, string title)
    {
        return new SpecialistReviewFinding
        {
            FindingId = id,
            Dimension = QualityDimension.Security,
            Title = title,
            Rationale = "Rationale.",
            Conclusion = ReviewConclusion.Fail,
            EvidenceCondition = EvidenceCondition.Sufficient,
            Severity = "High",
        };
    }
}
