using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.PilotIngress;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

public sealed record RemediationPathVerificationPrepareResult(
    RemediationPathVerificationContext Context,
    AnalysisCoverageSummary Coverage,
    SecureNowAnalysisRecoveryJob? Job);

public static class RemediationPathVerificationContextFactory
{
    public static async Task<RemediationPathVerificationPrepareResult?> TryPrepareAsync(
        ScopeContext scope,
        RemediationPathNarrative pathNarrative,
        AzureInventorySnapshotDetailReadModel verificationSnapshot,
        ISecurityEvidencePathRepository pathRepository,
        SecureNowCoverageReceiptReader receiptReader,
        IOptionsMonitor<AnalysisStageExecutionOptions>? executionOptions,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(pathNarrative);
        ArgumentNullException.ThrowIfNull(verificationSnapshot);
        ArgumentNullException.ThrowIfNull(pathRepository);
        ArgumentNullException.ThrowIfNull(receiptReader);

        byte[] canonicalHash = Convert.FromHexString(pathNarrative.CanonicalHopHashHex);
        ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(
            scope.ToProjectScopeKey(),
            verificationSnapshot.Header.SnapshotId);
        IReadOnlyList<SecurityEvidencePathRecord> snapshotPaths =
            await pathRepository.ListBySnapshotAsync(snapshotScope, cancellationToken);

        var (job, claim, rejection, verified, resourceGap, resourceCoverage) =
            await receiptReader.ReadAsync(scope, verificationSnapshot.Header, cancellationToken);

        DateTime nowUtc = TimeProvider.System.UtcNowDateTime();
        int maxAgeHours = executionOptions?.CurrentValue.SecureNowReuseMaxAgeHours ?? 24;
        AnalysisCoverageSummary coverage = SecureNowPathAnalysisCoverage.Evaluate(
            verificationSnapshot.Header,
            job,
            claim,
            rejection,
            verified,
            hasSearchLimits: false,
            hasUnevaluatedPaths: false,
            hasUnrankedPaths: false,
            nowUtc,
            maxAgeHours,
            resourceGap,
            resourceCoverage);

        PathAnalysisCompletionStateV1 completion = PilotIngressPathAnalysisCompletionEvaluator.Evaluate(coverage);

        return new RemediationPathVerificationPrepareResult(
            new RemediationPathVerificationContext
            {
                PathAnalysisCompleted = completion == PathAnalysisCompletionStateV1.TrustedComplete,
                SourcePathCanonicalHash = canonicalHash,
                VerificationSnapshotPaths = snapshotPaths,
            },
            coverage,
            job);
    }
}