using System.Text.Json;

using System.Text;

using ArchLucid.Application.Architecture;
using ArchLucid.Application.Assurance.Fnd150;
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
    IDeploymentConfigurationProvenanceQueryService deploymentProvenanceQueryService,
    ISecondOrderRiskAssuranceReceiptQueryService secondOrderRiskAssuranceReceiptQueryService) : IRunExportPackageBuilder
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

    private readonly ISecondOrderRiskAssuranceReceiptQueryService _secondOrderRiskAssuranceReceiptQueryService =
        secondOrderRiskAssuranceReceiptQueryService
        ?? throw new ArgumentNullException(nameof(secondOrderRiskAssuranceReceiptQueryService));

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
        RunExportPackageBuildOptions? buildOptions = null,
        CancellationToken ct = default)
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
        string? secondOrderOfflineExportJson =
            await TrySerializeSecondOrderOfflineExportAsync(runId, buildOptions, ct).ConfigureAwait(false);

        ArtifactPackage package = _artifactPackagingService.BuildRunExportPackage(
            runId,
            material.ManifestId,
            artifacts,
            material.ManifestJson,
            material.TraceJson,
            material.ReadmeContext,
            renderedArchitectureDiagramPng: renderedDiagramPng,
            deploymentProvenanceJson: deploymentProvenanceJson,
            fnd147SecondOrderOfflineExportJson: secondOrderOfflineExportJson);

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

    private async Task<string?> TrySerializeSecondOrderOfflineExportAsync(
        Guid runId,
        RunExportPackageBuildOptions? buildOptions,
        CancellationToken cancellationToken)
    {
        if (buildOptions is not { IncludeFnd147SecondOrderOfflineExport: true })
        {
            return null;
        }

        string releaseSha = buildOptions.ReleaseSha ?? string.Empty;

        if (releaseSha.Length != 40 || !releaseSha.All(Uri.IsHexDigit))
        {
            return null;
        }

        string runIdText = runId.ToString("D");
        SecondOrderRiskAssuranceReceiptResponse? receipt = await _secondOrderRiskAssuranceReceiptQueryService
            .TryBuildAsync(
                runIdText,
                buildOptions.Product,
                new SecondOrderRiskAssuranceReceiptRequest(),
                cancellationToken)
            .ConfigureAwait(false);

        if (receipt is null)
        {
            return null;
        }

        SecondOrderRiskArchitectureRunReceiptExportDocument export =
            SecondOrderRiskArchitectureRunReceiptExportMapper.Map(receipt, releaseSha);

        byte[] canonical = SecondOrderRiskArchitectureRunReceiptExportMapper.CanonicalExportBytes(export);

        return Encoding.UTF8.GetString(canonical);
    }
}
