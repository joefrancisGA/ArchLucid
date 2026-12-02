using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.ArchitectureIntelligence;

public sealed class AdversarialReviewService : IAdversarialReviewService
{
    public AdversarialReviewResult Review(IReadOnlyList<SpecialistReviewFinding> findings)
    {
        return Review(findings, integrityPassedFindingIds: null);
    }

    public AdversarialReviewResult Review(
        IReadOnlyList<SpecialistReviewFinding> findings,
        IReadOnlySet<string>? integrityPassedFindingIds)
    {
        ArgumentNullException.ThrowIfNull(findings);

        List<SpecialistReviewFinding> substantiatedFindings = [];
        List<AdversarialChallenge> challenges = [];

        foreach (SpecialistReviewFinding finding in findings)
        {
            bool substantiated = integrityPassedFindingIds?.Contains(finding.FindingId) == true;

            if (substantiated)
            {
                substantiatedFindings.Add(finding);

                if (SelectiveHighSeverityAdversarialPolicy.RequiresRecheck(finding))
                {
                    challenges.Add(SelectiveHighSeverityAdversarialPolicy.CreateRecheckChallenge(finding));
                }

                continue;
            }

            AdversarialChallenge challenge = CreateChallenge(finding);

            if (AdversarialChallengeLaneGuard.ShouldDropChallenge(challenge))
                continue;

            challenges.Add(challenge);
        }

        return new AdversarialReviewResult
        {
            SubstantiatedFindings = substantiatedFindings,
            Challenges = challenges,
            // No independently adjudicated labels are available for this review.
        };
    }

    public IReadOnlyList<string> ToOpenQuestions(AdversarialReviewResult adversarialResult)
    {
        ArgumentNullException.ThrowIfNull(adversarialResult);

        return adversarialResult.Challenges
            .Where(NeedsOpenQuestion)
            .Select(challenge =>
                $"{challenge.Hypothesis} — falsify/confirm with: {challenge.FalsificationEvidenceNeeded}")
            .ToList();
    }

    internal static bool NeedsOpenQuestion(AdversarialChallenge challenge) =>
        !challenge.Suppressed &&
        challenge.InventoryProbe?.Outcome is not (InventoryFalsificationOutcome.Refuted or
            InventoryFalsificationOutcome.SurvivedWithinTestedScope);

    internal static async Task<AdversarialReviewResult> ReviewWithinVerificationBudgetAsync(
        IAsyncAdversarialReviewService reviewer,
        IReadOnlyList<SpecialistReviewFinding> findings,
        IReadOnlyDictionary<string, EvidenceValidationResult> validationByFindingId,
        CancellationToken cancellationToken)
    {
        bool IsDeferred(SpecialistReviewFinding finding) =>
            validationByFindingId.TryGetValue(finding.FindingId, out EvidenceValidationResult? validation) &&
            validation.SemanticVerificationDeferredReason is not null;

        SpecialistReviewFinding[] deferred = findings.Where(IsDeferred).ToArray();
        // A subsequent model challenge must not become an alternate route around a known deferral.
        IReadOnlyList<SpecialistReviewFinding> eligible = deferred.Length == 0
            ? findings : findings.Where(finding => !IsDeferred(finding)).ToArray();

        AdversarialReviewResult review;
        if (eligible.Count == 0)
        {
            // Avoid invoking the reviewer (which may trigger an LLM request) when there is nothing eligible.
            review = new AdversarialReviewResult
            {
                SubstantiatedFindings = [],
                Challenges = [],
                // No independently adjudicated labels are available for this review.
            };
        }
        else
        {
            HashSet<string> supportedIds = EvidenceSupportTierResolver.SupportedFindingIds(validationByFindingId.Values.ToArray());
            review = await reviewer.ReviewAsync(eligible, supportedIds, cancellationToken)
                .ConfigureAwait(false);
        }

        foreach (SpecialistReviewFinding finding in deferred)
        {
            if (SelectiveHighSeverityAdversarialPolicy.IsHighOrCriticalSeverity(finding.Severity))
            {
                review.Challenges.Add(new AdversarialChallenge
                {
                    ChallengeId = Guid.NewGuid().ToString("N"),
                    SourceFindingId = finding.FindingId,
                    Hypothesis = $"Semantic verification was deferred for finding {finding.FindingId}.",
                    FalsificationEvidenceNeeded = SemanticVerificationBudget.HumanReviewGuidance,
                    Lane = AdversarialLane.AdversarialChallenge,
                });
            }
            else
            {
                AdversarialChallenge challenge = CreateChallenge(finding);
                if (!AdversarialChallengeLaneGuard.ShouldDropChallenge(challenge))
                    review.Challenges.Add(challenge);
            }
        }

        return review;
    }

    internal static void RecordInventoryCounterexamples(
        AdversarialReviewResult review,
        IReadOnlyList<SpecialistReviewFinding> findings,
        IReadOnlyDictionary<string, EvidenceValidationResult> validationByFindingId)
    {
        foreach (SpecialistReviewFinding finding in findings)
        {
            bool network = finding.PublicNetworkAccessDisabledResourceId.HasValue;
            bool tls = TrustPublishGate.RequiresStorageTlsVerification(finding);
            bool sharedKey = TrustPublishGate.RequiresStorageSharedKeyVerification(finding);
            int claimCount = (network ? 1 : 0) + (tls ? 1 : 0) + (sharedKey ? 1 : 0);
            if (claimCount == 0)
                continue;

            validationByFindingId.TryGetValue(finding.FindingId, out EvidenceValidationResult? validation);
            InventoryFalsificationProbe probe;
            string hypothesis;
            string evidenceNeeded;

            if (claimCount > 1)
            {
                probe = new(InventoryFalsificationOutcome.HumanReviewRequired,
                    "Multiple inventory claims were proposed. No observation is attributed to the compound claim.", null);
                hypothesis = "A compound Azure inventory claim needs separate, resource-bound checks.";
                evidenceNeeded = "Separate the proposed settings and identify one scoped resource for each.";
            }
            else if (tls)
            {
                Guid? tlsResource = finding.StorageMinimumTls12ResourceId;
                probe = StorageInventoryCounterexample.EvaluateMinimumTls(tlsResource, validation?.StorageMinimumTls);
                hypothesis = tlsResource is Guid id && id != Guid.Empty
                    ? ScopedPublicNetworkAccessVerifier.StorageTlsTitle(id)
                    : "An unidentified Azure Storage account is configured with minimum TLS 1.2.";
                evidenceNeeded = "Compare the exact resource's scoped minimumTlsVersion setting with 1.2.";
            }
            else if (sharedKey)
            {
                Guid? sharedKeyResource = finding.StorageSharedKeyAccessDisabledResourceId;
                probe = StorageInventoryCounterexample.EvaluateSharedKey(sharedKeyResource, validation?.StorageSharedKeyAccess);
                hypothesis = sharedKeyResource is Guid id && id != Guid.Empty
                    ? ScopedPublicNetworkAccessVerifier.StorageSharedKeyTitle(id)
                    : "Shared Key access is disabled for an unidentified Azure Storage account.";
                evidenceNeeded = "Check whether the exact resource's scoped allowSharedKeyAccess setting is true.";
            }
            else
            {
                Guid resourceId = finding.PublicNetworkAccessDisabledResourceId.GetValueOrDefault();
                PublicNetworkAccessVerification? observation = validation?.PublicNetworkAccess;
                probe = PublicNetworkAccessCounterexample.Evaluate(
                    observation?.CloudResourceId == resourceId && resourceId != Guid.Empty ? observation : null,
                    hasResourceBinding: resourceId != Guid.Empty);
                hypothesis = resourceId == Guid.Empty
                    ? "Public network access is disabled for an unidentified Azure resource."
                    : ScopedPublicNetworkAccessVerifier.Title(resourceId);
                evidenceNeeded = "Check whether the exact scoped Azure inventory property is Enabled.";
            }

            review.Challenges.Add(new AdversarialChallenge
            {
                ChallengeId = Guid.NewGuid().ToString("N"),
                SourceFindingId = finding.FindingId,
                Hypothesis = hypothesis,
                FalsificationEvidenceNeeded = evidenceNeeded,
                InventoryProbe = probe,
                Lane = AdversarialLane.AdversarialChallenge,
            });
        }
    }

    private static AdversarialChallenge CreateChallenge(SpecialistReviewFinding finding)
    {
        string falsificationEvidence = BuildFalsificationEvidenceNeeded(finding);
        bool suppressed = string.IsNullOrWhiteSpace(falsificationEvidence);

        return new AdversarialChallenge
        {
            ChallengeId = Guid.NewGuid().ToString("N"),
            SourceFindingId = finding.FindingId,
            Hypothesis = $"Challenge finding: {finding.Title}",
            FalsificationEvidenceNeeded = falsificationEvidence,
            Confidence = finding.Confidence,
            Lane = AdversarialLane.AdversarialChallenge,
            Suppressed = suppressed,
            SuppressionReason = suppressed
                ? "Challenge suppressed because falsification evidence was not specified."
                : null,
        };
    }

    private static string BuildFalsificationEvidenceNeeded(SpecialistReviewFinding finding)
    {
        if (finding.Conclusion == ReviewConclusion.Pass)
        {
            return string.Empty;
        }

        return $"Provide artifact-backed evidence that disproves or supports: {finding.Rationale}";
    }
}
