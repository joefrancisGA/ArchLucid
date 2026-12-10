using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

internal sealed record ReviewedPortfolioAttestation(string Purpose, int SchemaVersion, DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt, string ReviewedProposalSha256, RemediationPortfolioProposal Proposal,
    PortfolioUncertainty.Pin Pin, PortfolioUncertainty.Request Request);

/// <summary>Reads one current, independently reviewed project portfolio. Advisory report only.</summary>
public sealed class SignedReviewedPortfolioReport(IConfiguration configuration, TimeProvider clock,
    RemediationPortfolioGraphReader graphs, PortfolioUncertainty.IOptimizer optimizer, OperationalSafetyPolicySettings policies,
    RemediationPortfolioExplanationService explanations)
{
    internal const string Section = "InfraEvidence:ReviewedRemediationPortfolio";
    internal const string Purpose = "archlucid.infra-evidence.reviewed-remediation-portfolio";
    internal const string Suffix = ".reviewed-portfolio.json";
    private static readonly TimeSpan MaximumValidity = TimeSpan.FromMinutes(15);

    internal async Task<string?> ReadAsync(ProjectScopeKey project, CancellationToken cancellationToken)
    {
        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, Suffix,
            project.TenantId, project.WorkspaceId, project.ProjectId, project.ProjectId, cancellationToken);
        if (verified is null)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<ReviewedPortfolioAttestation>(verified.Payload, SignedReviewedOperationalPlanSource.Wire);
            if (proof is not { Purpose: Purpose, SchemaVersion: 1, Proposal.Binding.Scope: { } scope,
                    Pin.Graph.Binding.Scope: { } graphScope, Request.Capture.Services: { Count: > 0 and <= 8 } services,
                    Request.Planning.Search: { MaxSearchNodes: > 0 and <= 10_000 } budget }
                || project != scope.Project || graphScope != scope || proof.Pin.Graph.Binding != proof.Proposal.Binding
                || !IsCurrent(proof, clock.GetUtcNow())
                || budget.Timeout <= TimeSpan.Zero || budget.Timeout > TimeSpan.FromSeconds(1)
                || ReusesOtherPurposeKey(project))
                return null;

            if (!await PoliciesCurrentAsync(services, cancellationToken).ConfigureAwait(false))
                return null;

            var graph = await graphs.ReadAsync(scope, proof.Proposal, proof.ReviewedProposalSha256, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsCurrent(proof, clock.GetUtcNow()))
                return null;

            var result = optimizer.OptimizeUnderUncertainty(proof.Pin, graph, proof.Request, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (result.Verdict == PortfolioUncertainty.Verdict.InvalidInput || !IsCurrent(proof, clock.GetUtcNow()))
                return null;

            if (!await PoliciesCurrentAsync(services, cancellationToken).ConfigureAwait(false))
                return null;

            var currentProof = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, Suffix,
                project.TenantId, project.WorkspaceId, project.ProjectId, project.ProjectId, cancellationToken);
            if (currentProof?.Digest != verified.Digest || !IsCurrent(proof, clock.GetUtcNow()))
                return null;

            PortfolioExplanation.Plan? reviewedPlan = result.Recommended is { Portfolio: { } recommended }
                ? explanations.ExplainRecommendedPortfolio(graph, proof.Request.Planning, recommended, [], cancellationToken)
                : null;

            return PortfolioExplanationView.RenderUncertaintyHtml(result, reviewedPlan);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException
            or FormatException or CryptographicException or NotSupportedException)
        {
            return null;
        }
    }

    private async Task<bool> PoliciesCurrentAsync(IReadOnlyList<PortfolioUncertainty.Service> services,
        CancellationToken cancellationToken)
    {
        foreach (var service in services)
        {
            if (service is null || !OperationalSafetyPolicyRules.IsValidServiceId(service.Id) || service.Policy is null)
                return false;

            var current = await policies.ReadAsync(service.Id, cancellationToken).ConfigureAwait(false);
            if (!string.Equals(service.Policy.Pin, current.Effective.Pin, StringComparison.Ordinal))
                return false;
        }

        return true;
    }

    internal static bool IsCurrent(ReviewedPortfolioAttestation proof, DateTimeOffset now) =>
        proof.IssuedAt.Offset == TimeSpan.Zero && proof.ExpiresAt.Offset == TimeSpan.Zero && proof.IssuedAt <= now
        && proof.ExpiresAt > now && proof.ExpiresAt - proof.IssuedAt <= MaximumValidity;

    private bool ReusesOtherPurposeKey(ProjectScopeKey project)
    {
        string coordinate = $"Scopes:{project.TenantId:N}:{project.WorkspaceId:N}:{project.ProjectId:N}:PublicKeyBase64";
        string? current = configuration[$"{Section}:{coordinate}"];
        if (string.IsNullOrWhiteSpace(current))
            return true;
        byte[] actual = Convert.FromBase64String(current);
        foreach (string section in new[] { SignedReviewedOperationalPlanSource.Section, "SecureNow:OperationalDnsCoverageEvidence" })
        {
            string? other = configuration[$"{section}:{coordinate}"];
            if (!string.IsNullOrWhiteSpace(other) && actual.AsSpan().SequenceEqual(Convert.FromBase64String(other)))
                return true;
        }
        return false;
    }
}
