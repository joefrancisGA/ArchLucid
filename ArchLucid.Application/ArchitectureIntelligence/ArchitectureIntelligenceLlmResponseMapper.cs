using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.ArchitectureIntelligence;

using static ArchitectureIntelligenceLlmResponseShapes;

internal static class ArchitectureIntelligenceLlmResponseMapper
{
    internal static string BuildModelSummaryPrompt(ArchitectureKnowledgeModel model, QualityDimension? dimension)
    {
        IEnumerable<ArchitectureModelElement> elements = model.Elements;

        if (dimension is not null)
        {
            elements = elements.Take(50);
        }

        string elementSummary = string.Join(
            "\n",
            elements.Select(element => $"- [{element.Kind}] {element.Name}: {element.Description ?? element.Provenance.Notes}"));

        string dimensionLine = dimension is null ? string.Empty : $"Focus dimension: {dimension}\n";

        return dimensionLine +
               $"ModelId: {model.ModelId}\n" +
               $"TenantId: {model.TenantId}\n" +
               $"Elements ({model.Elements.Count}):\n{elementSummary}";
    }

    internal static ArchitectureModelElement? MapExtractionElement(ExtractionElementShape item, string artifactId)
    {
        if (string.IsNullOrWhiteSpace(item.Name))
        {
            return null;
        }

        if (!global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(item.Kind, ignoreCase: true, out ArchitectureElementKind kind))
        {
            kind = ArchitectureElementKind.Assumption;
        }

        SupportStatus supportStatus = ParseSupportStatus(item.SupportStatus);
        ClaimOrigin origin = ParseClaimOrigin(item.Origin);

        return new ArchitectureModelElement
        {
            ElementId = Guid.NewGuid().ToString("N"),
            Kind = kind,
            Name = item.Name.Trim(),
            Description = item.Description?.Trim(),
            ExtractionConfidence = ClampConfidence(item.Confidence),
            SourcePassageIds = [artifactId],
            Provenance = new ClaimProvenance
            {
                Origin = origin,
                SupportStatus = supportStatus,
                Confidence = ClampConfidence(item.Confidence),
                SourceArtifactId = artifactId,
                Notes = item.Notes?.Trim(),
            },
        };
    }

    internal static SpecialistReviewFinding MapReviewFinding(ReviewFindingShape item, QualityDimension dimension)
    {
        Guid? resourceId = item.PublicNetworkAccessDisabledResourceId is string candidate
            ? (Guid.TryParse(candidate, out Guid parsed) ? parsed : Guid.Empty)
            : null;
        Guid? tlsResourceId = item.StorageMinimumTls12ResourceId is string tlsCandidate
            ? (Guid.TryParse(tlsCandidate, out Guid parsedTls) ? parsedTls : Guid.Empty)
            : null;
        Guid? sharedKeyResourceId = item.StorageSharedKeyAccessDisabledResourceId is string sharedKey
            ? (Guid.TryParse(sharedKey, out Guid parsedSharedKey) ? parsedSharedKey : Guid.Empty)
            : null;
        ReviewConclusion conclusion = resourceId.HasValue || tlsResourceId.HasValue || sharedKeyResourceId.HasValue
            ? ReviewConclusion.Pass
            : ParseReviewConclusion(item.Conclusion);

        return new SpecialistReviewFinding
        {
            FindingId = Guid.NewGuid().ToString("N"),
            Dimension = dimension,
            Title = sharedKeyResourceId is Guid sharedId ? ScopedPublicNetworkAccessVerifier.StorageSharedKeyTitle(sharedId)
                : tlsResourceId is Guid tlsId ? ScopedPublicNetworkAccessVerifier.StorageTlsTitle(tlsId)
                : resourceId is Guid id ? ScopedPublicNetworkAccessVerifier.Title(id) : item.Title?.Trim() ?? string.Empty,
            Rationale = sharedKeyResourceId.HasValue ? ScopedPublicNetworkAccessVerifier.StorageSharedKeyRationale
                : tlsResourceId.HasValue ? ScopedPublicNetworkAccessVerifier.StorageTlsRationale
                : resourceId.HasValue ? ScopedPublicNetworkAccessVerifier.Rationale : item.Rationale?.Trim() ?? string.Empty,
            PublicNetworkAccessDisabledResourceId = resourceId,
            StorageMinimumTls12ResourceId = tlsResourceId,
            StorageSharedKeyAccessDisabledResourceId = sharedKeyResourceId,
            Conclusion = conclusion,
            EvidenceCondition = EvidenceCondition.Unverified,
            GovernanceDisposition = GovernanceDisposition.Open,
            Confidence = ClampConfidence(item.Confidence),
            Severity = string.IsNullOrWhiteSpace(item.Severity) ? "Severity was not stored." : item.Severity.Trim(),
            Provenance = new ClaimProvenance
            {
                Origin = ClaimOrigin.ModelInferred,
                SupportStatus = SupportStatus.NotYetEvaluated,
                Confidence = ClampConfidence(item.Confidence),
                Notes = resourceId.HasValue || tlsResourceId.HasValue ? null : item.Notes?.Trim(),
            },
        };
    }

    internal static ArchitectureRecommendation MapRecommendation(RecommendationShape item)
    {
        string proposedChange = item.ProposedChange?.Trim() ?? string.Empty;

        return new ArchitectureRecommendation
        {
            RecommendationId = ArchitectureRecommendationStableId.FromLlmRecommendation(
                item.Problem!.Trim(),
                proposedChange,
                item.AffectedRequirementOrQualityAttribute),
            Problem = item.Problem!.Trim(),
            Evidence = item.Evidence?.Trim() ?? string.Empty,
            AffectedRequirementOrQualityAttribute = item.AffectedRequirementOrQualityAttribute?.Trim() ?? string.Empty,
            ConsequenceOfInaction = item.ConsequenceOfInaction?.Trim() ?? string.Empty,
            ProposedChange = proposedChange,
            Alternatives = item.Alternatives?
                .Where(alternative => !string.IsNullOrWhiteSpace(alternative))
                .Select(alternative => alternative.Trim())
                .ToList() ?? [],
            ValidationMethod = item.ValidationMethod is null
                ? "Validation method was not stored."
                : item.ValidationMethod.Trim(),
            Confidence = ClampConfidence(item.Confidence),
            RequiresHumanApproval = item.RequiresHumanApproval,
            Effort = new EffortEstimate
            {
                Band = item.EffortBand is null ? "Effort band was not stored." : item.EffortBand.Trim(),
                BasisNotes = item.Notes?.Trim() ?? string.Empty,
                ImplementationEstimateAvailable = item.EffortBand is not null,
            },
            RiskReduction = new RiskReductionEstimate
            {
                Level = item.RiskReductionLevel is null
                    ? "Risk reduction was not stored."
                    : item.RiskReductionLevel.Trim(),
                ScenarioNotes = item.Notes?.Trim(),
            },
            Provenance = new ClaimProvenance
            {
                Origin = ClaimOrigin.ModelInferred,
                SupportStatus = string.IsNullOrWhiteSpace(item.Evidence)
                    ? SupportStatus.Unsupported
                    : SupportStatus.IndirectlySupported,
                Confidence = ClampConfidence(item.Confidence),
                Notes = item.Notes?.Trim(),
            },
        };
    }

    private static double ClampConfidence(double? confidence)
    {
        double value = confidence ?? 0.5;

        if (value < 0)
        {
            return 0;
        }

        if (value > 1)
        {
            return 1;
        }

        return value;
    }

    private static SupportStatus ParseSupportStatus(string? value)
    {
        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(value, ignoreCase: true, out SupportStatus parsed))
        {
            return parsed;
        }

        return SupportStatus.NotYetEvaluated;
    }

    private static ClaimOrigin ParseClaimOrigin(string? value)
    {
        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(value, ignoreCase: true, out ClaimOrigin parsed))
        {
            return parsed;
        }

        return ClaimOrigin.ModelInferred;
    }

    private static ReviewConclusion ParseReviewConclusion(string? value)
    {
        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(value, ignoreCase: true, out ReviewConclusion parsed))
        {
            return parsed;
        }

        return ReviewConclusion.Indeterminate;
    }

}
