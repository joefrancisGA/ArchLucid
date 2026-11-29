using ArchLucid.Core.Evidence;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.AgentEvaluation;

namespace ArchLucid.AgentRuntime.PromptInjection;

/// <inheritdoc cref="IAgentEvidenceUntrustedInputSanitizer" />
public sealed class AgentEvidenceUntrustedInputSanitizer : IAgentEvidenceUntrustedInputSanitizer
{
    /// <inheritdoc />
    public Task SanitizeAsync(
        AgentEvidencePackage evidence,
        ArchitectureRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        SanitizeArchitectureRequest(request);
        SanitizeRequestEvidence(evidence.Request);
        SanitizeEvidencePackageScalars(evidence);

        foreach (PolicyEvidence policy in evidence.Policies)
        {
            if (policy is null)
                continue;

            policy.Title = AzureResourceTagPromptSanitizer.SanitizeScalar(policy.Title);
            policy.Summary = AzureResourceTagPromptSanitizer.SanitizeScalar(policy.Summary);
            SanitizeStringList(policy.RequiredControls);
            SanitizeStringList(policy.Tags);
        }

        foreach (ServiceCatalogEvidence service in evidence.ServiceCatalog)
        {
            if (service is null)
                continue;

            service.ServiceName = AzureResourceTagPromptSanitizer.SanitizeScalar(service.ServiceName);
            service.Summary = AzureResourceTagPromptSanitizer.SanitizeScalar(service.Summary);
            SanitizeStringList(service.RecommendedUseCases);
        }

        foreach (PatternEvidence pattern in evidence.Patterns)
        {
            if (pattern is null)
                continue;

            pattern.Name = AzureResourceTagPromptSanitizer.SanitizeScalar(pattern.Name);
            pattern.Summary = AzureResourceTagPromptSanitizer.SanitizeScalar(pattern.Summary);
            SanitizeStringList(pattern.SuggestedServices);
        }

        if (evidence.PriorManifest is not null)
        {
            PriorManifestEvidence prior = evidence.PriorManifest;

            prior.ManifestVersion = AzureResourceTagPromptSanitizer.SanitizeScalar(prior.ManifestVersion);
            prior.Summary = AzureResourceTagPromptSanitizer.SanitizeScalar(prior.Summary);
            SanitizeStringList(prior.ExistingServices);
            SanitizeStringList(prior.ExistingDatastores);
            SanitizeStringList(prior.ExistingRequiredControls);
        }

        foreach (EvidenceNote note in evidence.Notes)
        {
            if (note is null)
                continue;

            note.Message = AzureResourceTagPromptSanitizer.SanitizeScalar(note.Message);
        }

        return Task.CompletedTask;
    }

    private static void SanitizeArchitectureRequest(ArchitectureRequest request)
    {
        request.RequestId = SanitizePromptIdentifier(request.RequestId);
        request.SystemName = AzureResourceTagPromptSanitizer.SanitizeScalar(request.SystemName);
        request.Environment = AzureResourceTagPromptSanitizer.SanitizeScalar(request.Environment);
        request.Description = AzureResourceTagPromptSanitizer.SanitizeScalar(request.Description);
        SanitizeStringList(request.Constraints);
        SanitizeStringList(request.RequiredCapabilities);
        SanitizeStringList(request.Assumptions);
    }

    private static void SanitizeEvidencePackageScalars(AgentEvidencePackage evidence)
    {
        // DefaultEvidenceBuilder creates a 32-character hexadecimal GUID. Keep that
        // canonical storage key intact. All other identifiers still pass through quarantine.
        if (evidence.EvidencePackageId is not { Length: 32 } id || !id.All(char.IsAsciiHexDigit))
            evidence.EvidencePackageId = SanitizePromptIdentifier(evidence.EvidencePackageId);
        evidence.SystemName = AzureResourceTagPromptSanitizer.SanitizeScalar(evidence.SystemName);
        evidence.Environment = AzureResourceTagPromptSanitizer.SanitizeScalar(evidence.Environment);
    }

    private static string SanitizePromptIdentifier(string? value)
    {
        string escaped = AzureResourceTagPromptSanitizer.EscapeCustomerMarkersAfterControlStrip(value);

        return AzureResourceTagPromptSanitizer.SanitizeScalar(escaped);
    }

    private static void SanitizeRequestEvidence(RequestEvidence request)
    {
        request.Description = AzureResourceTagPromptSanitizer.SanitizeScalar(request.Description);
        SanitizeStringList(request.Constraints);
        SanitizeStringList(request.RequiredCapabilities);
        SanitizeStringList(request.Assumptions);
    }

    private static void SanitizeStringList(List<string>? rows)
    {
        if (rows is null)
            return;

        for (int i = 0; i < rows.Count; i++)
            rows[i] = AzureResourceTagPromptSanitizer.SanitizeScalar(rows[i]);
    }
}
