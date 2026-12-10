using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.InfraEvidence.SecurityAssetAssertions;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

/// <summary>Builds a <see cref="SecureNowCoverageReceiptReader"/> with verified SecureNow completion for one snapshot.</summary>
internal static class PilotIngressTrustedSecureNowCoverageBuilder
{
    internal const string RecoveryInputVersion = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    internal static async Task<SecureNowCoverageReceiptReader> BuildForSnapshotAsync(
        ScopeContext scope,
        AzureInventorySnapshotDetailReadModel verificationSnapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(verificationSnapshot);

        Guid snapshotId = verificationSnapshot.Header.SnapshotId;
        ProjectScopeKey projectScope = ProjectScopeKey.From(scope);
        DateTimeOffset now = verificationSnapshot.Header.CapturedUtc!.Value.AddMinutes(30);
        FakeTimeProvider clock = new(now);

        Mock<IAzureInventorySnapshotRepository> snapshotLookup = new();
        snapshotLookup
            .Setup(repository => repository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken))
            .ReturnsAsync(verificationSnapshot.Header);

        Mock<ISecurityEvidencePathSearchCoverageRepository> searchCoverage = new();
        searchCoverage
            .Setup(repository => repository.ListBySnapshotAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<ISecurityEvidencePathRepository> pathWitness = new();
        pathWitness
            .Setup(repository => repository.ListWithHopsBySnapshotAsync(
                It.IsAny<ProjectSnapshotScopeKey>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IAnalysisRecoveryRepository> checkpoints = new(MockBehavior.Strict);
        SecureNowDependencyInputs dependencyInputs = new(
            new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
            snapshotLookup.Object,
            pathWitness.Object,
            searchCoverage.Object,
            Mock.Of<ISecurityAssetAssertionResolver>(),
            Mock.Of<ISecurityEvidencePathRankRepository>(),
            Mock.Of<IRemediationPatternRepository>(),
            checkpoints.Object,
            Mock.Of<IArchitectureDiagramReconciliationRepository>(),
            clock);

        SecureNowDependencyReceipt? baseReceipt = await dependencyInputs.CreateReceiptAsync(
            scope,
            verificationSnapshot.Header,
            RecoveryInputVersion,
            maxAgeHours: 24,
            complete: true,
            cancellationToken);

        if (baseReceipt is null)
            throw new InvalidOperationException("Pilot fixture could not create a SecureNow dependency receipt.");

        ResourceAnalysisCoverageDetail coverageDetail = new(
            ResourceAnalysisCoverageProjection.Schema,
            AnalysisCoverageStates.Complete,
            snapshotId,
            new Dictionary<string, int>(StringComparer.Ordinal),
            OmittedRows: 0,
            Rows: []);

        Dictionary<string, string> storedBlobs = new(StringComparer.Ordinal);
        Mock<IArtifactBlobStore> blobs = new();
        blobs.SetupGet(store => store.CanWrite).Returns(true);
        blobs
            .Setup(store => store.TryGetExistingUriAsync("artifact-contents", It.IsAny<string>(), cancellationToken))
            .Returns((string _, string key, CancellationToken _) =>
                Task.FromResult(storedBlobs.ContainsKey(key) ? key : null));
        blobs
            .Setup(store => store.WriteAsync("artifact-contents", It.IsAny<string>(), It.IsAny<string>(), cancellationToken))
            .Returns((string _, string key, string value, CancellationToken _) =>
            {
                storedBlobs[key] = value;
                return Task.FromResult(key);
            });
        blobs
            .Setup(store => store.ReadAsync(It.IsAny<string>(), cancellationToken))
            .Returns((string key, CancellationToken _) => Task.FromResult(storedBlobs.GetValueOrDefault(key)));

        SecureNowResourceCoverageArtifact coverageArtifact = new(
            blobs.Object,
            NullLogger<SecureNowResourceCoverageArtifact>.Instance);
        ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(projectScope, snapshotId);
        string? coverageDigest = await coverageArtifact.TryWriteAsync(snapshotScope, coverageDetail, cancellationToken);

        if (coverageDigest is null)
            throw new InvalidOperationException("Pilot fixture could not retain resource-analysis coverage.");

        SecureNowDependencyReceipt receipt = baseReceipt with
        {
            ResourceAnalysisCoverageIncomplete = false,
            ResourceAnalysisCoverageModuleBuildId = FourRealityDriftResourceCoverage.ModuleBuildId,
            ResourceAnalysisCoverageDigest = coverageDigest,
        };

        string receiptJson = JsonSerializer.Serialize(receipt);
        SecureNowAnalysisRecoveryJob job = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            SnapshotId = snapshotId,
            SubscriptionId = verificationSnapshot.Header.SubscriptionId,
            InputVersion = RecoveryInputVersion,
            AdmittedUtc = verificationSnapshot.Header.CapturedUtc!.Value.AddMinutes(-5),
            DeadlineUtc = verificationSnapshot.Header.CapturedUtc!.Value.AddHours(2),
            Outcome = "succeeded",
        };

        checkpoints
            .Setup(repository => repository.ReadAsync(
                new AnalysisRecoveryStageKey(projectScope, "securenow", snapshotId, "job"),
                cancellationToken))
            .ReturnsAsync(new AnalysisRecoveryClaim
            {
                State = "succeeded",
                InputVersion = RecoveryInputVersion,
                ResultReference = receiptJson,
            });

        Mock<ISecureNowAnalysisRecoveryJobs> recoveryJobs = new(MockBehavior.Strict);
        recoveryJobs
            .Setup(jobs => jobs.TryGetAsync(projectScope, snapshotId, cancellationToken))
            .ReturnsAsync(job);

        return new SecureNowCoverageReceiptReader(
            recoveryJobs.Object,
            checkpoints.Object,
            dependencyInputs,
            coverageArtifact);
    }
}