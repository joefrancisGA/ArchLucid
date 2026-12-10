using System.Text.Json;

using ArchLucid.Application.Architecture;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.ArtifactSynthesis.Packaging;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Analysis;

/// <inheritdoc cref="IRunExportPackageBuilder" />
public sealed class RunExportPackageBuilder(
    IRunExportAuthorityMaterialLoader exportAuthorityMaterialLoader,
    IArtifactQueryService artifactQueryService,
    IArtifactPackagingService artifactPackagingService,
    IDeploymentConfigurationProvenanceQueryService deploymentProvenanceQueryService) : IRunExportPackageBuilder
{
    private const string RunNotFoundProblemType = "https://archlucid.example.org/errors#run-not-found";
    private const string ManifestNotFoundProblemType = "https://archlucid.example.org/errors#manifest-not-found";
    private const string DecisionReceiptSealedHashMismatchProblemType =
        "https://archlucid.example.org/errors#decision-receipt-sealed-hash-mismatch";
    private const string DecisionReceiptSealedIncompleteProblemType =
        "https://archlucid.example.org/errors#decision-receipt-sealed-incomplete";

    private readonly IRunExportAuthorityMaterialLoader _exportAuthorityMaterialLoader =
        exportAuthorityMaterialLoader ?? throw new ArgumentNullException(nameof(exportAuthorityMaterialLoader));

    private readonly IArtifactQueryService _artifactQueryService =
        artifactQueryService ?? throw new ArgumentNullException(nameof(artifactQueryService));

    private readonly IArtifactPackagingService _artifactPackagingService =
        artifactPackagingService ?? throw new ArgumentNullException(nameof(artifactPackagingService));

    private readonly IDeploymentConfigurationProvenanceQueryService _deploymentProvenanceQueryService =
        deploymentProvenanceQueryService
        ?? throw new ArgumentNullException(nameof(deploymentProvenanceQueryService));

    private static readonly JsonSerializerOptions DeploymentProvenanceExportJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    /// <inheritdoc />
    public async Task<RunExportPackageResult> BuildAsync(
        ScopeContext scope,
        Guid runId,
        byte[]? renderedDiagramPng,
        CancellationToken ct)
    {
        RunExportAuthorityMaterialLoadResult materialResult =
            await _exportAuthorityMaterialLoader.LoadAsync(scope, runId, ct);

        if (materialResult.Outcome == RunExportAuthorityMaterialLoadOutcome.RunNotFound)
            return RunExportPackageResult.NotFound(
                $"Run '{runId}' was not found.",
                RunNotFoundProblemType);

        if (materialResult.Outcome == RunExportAuthorityMaterialLoadOutcome.SealedReceiptHashMismatch)
        {
            return RunExportPackageResult.Conflict(
                $"Run '{runId}' export blocked: sealed decision receipt hash verification failed.",
                DecisionReceiptSealedHashMismatchProblemType);
        }

        if (materialResult.Outcome == RunExportAuthorityMaterialLoadOutcome.SealedReceiptIncomplete)
        {
            return RunExportPackageResult.Conflict(
                $"Run '{runId}' export blocked: sealed decision receipt fields are incomplete.",
                DecisionReceiptSealedIncompleteProblemType);
        }

        if (materialResult.Outcome != RunExportAuthorityMaterialLoadOutcome.Success || materialResult.Material is null)
            return RunExportPackageResult.NotFound(
                $"Run '{runId}' has no committed golden manifest available for export.",
                ManifestNotFoundProblemType);

        RunExportAuthorityMaterial material = materialResult.Material;

        IReadOnlyList<SynthesizedArtifact> artifacts = await _artifactQueryService.GetArtifactsByManifestIdAsync(
            scope,
            material.ManifestId,
            ct);

        string? deploymentProvenanceJson = await TrySerializeDeploymentProvenanceAsync(runId, ct).ConfigureAwait(false);

        ArtifactPackage package = _artifactPackagingService.BuildRunExportPackage(
            runId,
            material.ManifestId,
            artifacts,
            material.ManifestJson,
            material.TraceJson,
            material.ReadmeContext,
            renderedArchitectureDiagramPng: renderedDiagramPng,
            deploymentProvenanceJson: deploymentProvenanceJson);

        return RunExportPackageResult.Success(
            package.Content,
            package.ContentType,
            package.PackageFileName,
            material.ManifestId);
    }

    private async Task<string?> TrySerializeDeploymentProvenanceAsync(Guid runId, CancellationToken cancellationToken)
    {
        DeploymentConfigurationProvenanceResponse? provenance = await _deploymentProvenanceQueryService
            .TryGetByRunIdAsync(runId.ToString("D"), cancellationToken)
            .ConfigureAwait(false);

        if (provenance is null || provenance.Graphs.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(provenance, DeploymentProvenanceExportJsonOptions);
    }
}
