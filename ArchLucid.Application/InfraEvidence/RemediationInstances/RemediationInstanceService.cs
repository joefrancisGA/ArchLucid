using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.Governance;
using ArchLucid.Application.InfraEvidence.RemediationPatterns;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Queries;
using ArchLucid.Persistence.Serialization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using ArchLucid.Application.InfraEvidence.NsgChangeRemediation;
using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;
using ArchLucid.Core.InfraEvidence.PilotIngress;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public sealed partial class RemediationInstanceService(
    IProjectScopedRemediationInstanceRepository instanceRepository,
    IRemediationPatternMatchRepository matchRepository,
    IRemediationPatternRepository patternRepository,
    IOperationalSecurityExceptionRepository exceptionRepository,
    IAzureInventorySnapshotRepository snapshotRepository,
    IAdvisoryTerraformRepresentationService advisoryTerraformService,
    IAuditService auditService,
    IProjectScopedOperationalSecurityFindingRepository operationalFindingRepository,
    IRemediationPathNarrativeBuilder pathNarrativeBuilder,
    ISecurityEvidencePathRepository pathRepository,
    IAuditManualEvidenceRepository auditManualEvidenceRepository,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    IVerifiedRemediationControlAssociationRepository associationRepository,
    IArchitectureDiagramReconciliationRepository? reconciliationRepository = null,
    IInfraEvidenceRunReadAccess? runReadAccess = null,
    IOperationalPlanReviewAuthority? operationalReviewAuthority = null,
    TimeProvider? operationalReviewClock = null,
    ILogger<RemediationInstanceService>? operationalReviewLogger = null,
    IArchLucidUnitOfWorkFactory? unitOfWorkFactory = null,
    RemediationSecondOrderWorkbenchAdvisory? secondOrderWorkbenchAdvisory = null,
    SecureNowCoverageReceiptReader? pilotIngressCoverageReceiptReader = null,
    IOptionsMonitor<AnalysisStageExecutionOptions>? pilotIngressExecutionOptions = null) : IRemediationInstanceService, IRemediationOperationalPlanReview
{
    private readonly IArchLucidUnitOfWorkFactory? _unitOfWorkFactory = unitOfWorkFactory;
    private readonly IVerifiedRemediationControlAssociationRepository _associationRepository =
        associationRepository ?? throw new ArgumentNullException(nameof(associationRepository));

    private readonly ISecurityEvidencePathRepository _pathRepository =
        pathRepository ?? throw new ArgumentNullException(nameof(pathRepository));

    public async Task<RemediationInstanceOperationResult> CreateFromMatchAsync(
        ScopeContext scope,
        Guid findingId,
        string actorKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (string.IsNullOrWhiteSpace(actorKey))
        {
            return Failed("ActorKey is required.");
        }

        RemediationInstanceOperationResult? sealedManifestFailure =
            await TryEnsureSealedManifestForFindingAsync(scope, findingId, cancellationToken);

        if (sealedManifestFailure is not null)
            return sealedManifestFailure;

        RemediationPatternMatchResultRecord? activeMatch =
            await matchRepository.TryGetActiveMatchInScopeAsync(scope.ToProjectScopeKey(), findingId, cancellationToken);

        if (activeMatch is null)
            return Failed("No active remediation pattern match exists for the finding.");

        if (activeMatch.MatchKind == RemediationPatternMatchKind.Conflict)
            return Blocked("Remediation pattern match conflict must be resolved before creating an instance.");

        if (!RemediationInstanceGuard.IsStrongMatch(activeMatch.MatchKind))
            return Blocked("Only ExactMatch or ProbableMatch patterns may be used for remediation instances.");

        RemediationPatternVersionRecord? version = await patternRepository.TryGetVersionAsync(
            scope.TenantId,
            activeMatch.PatternId,
            activeMatch.PatternVersion,
            cancellationToken);

        if (!RemediationPatternFactoryGuard.TryValidateForFactoryUse(version, out string? rejection))
            return Blocked(rejection!);

        OperationalSecurityFindingRecord? finding =
            await operationalFindingRepository.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), findingId, cancellationToken);

        Guid? pathId = null;
        string? pathNarrativeJson = null;
        Guid? cloudResourceId = finding?.CloudResourceId;

        if (finding is not null
            && finding.PathId is Guid citedPathId
            && citedPathId != Guid.Empty)
        {
            RemediationPathNarrative? narrative = await pathNarrativeBuilder.TryBuildAsync(
                scope,
                finding,
                version!,
                cancellationToken);

            if (narrative is not null)
            {
                pathId = citedPathId;
                pathNarrativeJson = RemediationPathNarrativeJson.Serialize(narrative);

                if (cloudResourceId is null || cloudResourceId == Guid.Empty)
                {
                    cloudResourceId = narrative.AffectedDependencyCloudResourceIds.FirstOrDefault();
                }
            }
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        Guid instanceId = Guid.NewGuid();

        RemediationInstanceRecord instance = new()
        {
            InstanceId = instanceId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            FindingId = findingId,
            PatternId = activeMatch.PatternId,
            PatternVersionId = activeMatch.VersionId,
            PatternKey = activeMatch.PatternKey,
            FrozenPatternVersion = activeMatch.PatternVersion,
            AutomationLevel = version!.AutomationLevel,
            Status = RemediationInstanceStatus.Classified,
            CloudResourceId = cloudResourceId,
            PathId = pathId,
            PathNarrativeJson = pathNarrativeJson,
            CreatedByActorKey = actorKey.Trim(),
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        await instanceRepository.InsertInstanceInScopeAsync(scope.ToProjectScopeKey(), instance, cancellationToken);

        await LogAuditAsync(scope, actorKey, AuditEventTypes.RemediationInstanceCreated, instanceId, cancellationToken);

        return Succeeded(instanceId, RemediationInstanceStatus.Classified);
    }

    public async Task<RemediationInstanceOperationResult> RunPreflightAsync(
        ScopeContext scope,
        Guid instanceId,
        Guid inventorySnapshotId,
        string actorKey,
        CancellationToken cancellationToken = default)
    {
        RemediationInstanceRecord? instance = await RequireInstance(scope, instanceId, cancellationToken);

        if (instance is null)
            return Failed("Remediation instance was not found.");

        RemediationInstanceOperationResult? sealedManifestFailure =
            await TryEnsureSealedManifestForFindingAsync(scope, instance.FindingId, cancellationToken);

        if (sealedManifestFailure is not null)
            return sealedManifestFailure;

        if (instance.Status != RemediationInstanceStatus.Classified)
            return Failed("Preflight is only available while the instance is Classified.");

        RemediationPatternVersionRecord? version = await LoadFrozenVersionAsync(scope.TenantId, instance, cancellationToken);

        if (version is null)
            return Failed("Frozen remediation pattern version was not found.");

        AzureInventorySnapshotRecord? snapshotHeader =
            await snapshotRepository.TryGetBySnapshotIdAsync(scope, inventorySnapshotId, cancellationToken);

        if (snapshotHeader is null)
            return Failed("Inventory snapshot was not found.");

        AzureInventoryResourceRecord? preflightResource = null;
        IReadOnlyList<AzureInventoryTagReadModel> preflightTags = [];

        if (instance.CloudResourceId is Guid preflightCloudResourceId && preflightCloudResourceId != Guid.Empty)
        {
            (IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)? pagedResources =
                await snapshotRepository.ListResourcesBySnapshotIdPagedAsync(
                    scope,
                    inventorySnapshotId,
                    1,
                    1,
                    preflightCloudResourceId,
                    cancellationToken);

            preflightResource = pagedResources?.Items.FirstOrDefault();

            if (preflightResource is not null)
            {
                preflightTags = await snapshotRepository.ListResourceTagsByResourceRowIdAsync(
                    scope,
                    inventorySnapshotId,
                    preflightResource.ResourceRowId,
                    cancellationToken);
            }
        }

        AzureInventorySnapshotDetailReadModel snapshot = new()
        {
            Header = snapshotHeader,
            Resources = preflightResource is null ? [] : [preflightResource],
            Tags = preflightTags.ToList(),
        };

        RemediationPatternMatchResultRecord? activeMatch =
            await matchRepository.TryGetActiveMatchInScopeAsync(scope.ToProjectScopeKey(), instance.FindingId, cancellationToken);

        bool hasActiveException = await exceptionRepository.HasActiveExceptionForFindingInScopeAsync(
            scope.ToProjectScopeKey(),
            instance.FindingId,
            TimeProvider.System.UtcNowDateTime(),
            cancellationToken);

        RemediationInstancePreflightResult preflight = RemediationInstancePreflightEvaluator.Evaluate(
            scope,
            instance,
            version,
            activeMatch,
            hasActiveException,
            snapshot);

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        RemediationInstanceStatus nextStatus = preflight.Passed
            ? RemediationInstanceStatus.PreflightPassed
            : RemediationInstanceStatus.PreflightBlocked;

        if (!RemediationInstanceGuard.CanTransition(instance.Status, nextStatus, out string? transitionError))
            return Failed(transitionError ?? "Invalid remediation instance transition.");

        RemediationInstanceRecord updated = CloneInstance(
            instance,
            status: nextStatus,
            preflightSnapshotId: inventorySnapshotId,
            preflightResultJson: preflight.ResultJson,
            updatedUtc: utcNow);

        await instanceRepository.UpdateInScopeAsync(scope.ToProjectScopeKey(), ToMutation(updated), cancellationToken);

        if (!preflight.Passed)
            return Blocked(preflight.Blockers.ToArray());

        return Succeeded(instanceId, nextStatus);
    }

    public async Task<RemediationInstanceOperationResult> ApproveAsync(
        ScopeContext scope,
        Guid instanceId,
        string approverActorKey,
        CancellationToken cancellationToken = default)
    {
        RemediationInstanceRecord? instance = await RequireInstance(scope, instanceId, cancellationToken);

        if (instance is null)
            return Failed("Remediation instance was not found.");

        var operational = OperationalPlanReviewBinding.Read(instance.PreflightResultJson);
        if (operational.Managed)
        {
            if (operational.Marker is not { } marker)
            {
                await WriteOperationalReviewAuditAsync(scope, Guid.Empty, instanceId, approverActorKey,
                    "invalid-stored-operational-plan-binding", null, null, cancellationToken);
                return Failed("The current target requires fresh, target-bound preflight evidence. Create a new instance and preflight it.");
            }

            return await ReviewBoundOperationalStepAsync(scope, instance, approverActorKey, marker, null, cancellationToken);
        }

        return await ApproveLoadedAsync(scope, instance, approverActorKey, null, cancellationToken);
    }

    private async Task<RemediationInstanceOperationResult> ApproveLoadedAsync(ScopeContext scope, RemediationInstanceRecord instance,
        string approverActorKey, OperationalPlanReviewBinding.Review? operationalReview, CancellationToken cancellationToken)
    {
        Guid instanceId = instance.InstanceId;
        var binding = OperationalPlanReviewBinding.Read(instance.PreflightResultJson);
        if (binding.Managed != (operationalReview is not null) || binding.Managed && binding.Marker != operationalReview!.Marker)
            return Failed("A current operational plan review is required for this preflight.");

        RemediationInstanceOperationResult? sealedManifestFailure =
            await TryEnsureSealedManifestForFindingAsync(scope, instance.FindingId, cancellationToken);

        if (sealedManifestFailure is not null)
            return sealedManifestFailure;

        if (instance.Status != RemediationInstanceStatus.PreflightPassed)
            return Failed("Only preflight-passed instances may be approved.");

        RemediationInstanceOperationResult? secondOrderBlock =
            await TryBlockApprovalForSecondOrderRiskAsync(scope, cancellationToken);

        if (secondOrderBlock is not null)
            return secondOrderBlock;

        if (string.IsNullOrWhiteSpace(approverActorKey))
            return Failed("ApproverActorKey is required.");

        if (string.Equals(instance.CreatedByActorKey, approverActorKey.Trim(), StringComparison.OrdinalIgnoreCase))
            return Failed("Approver cannot be the same actor as the instance creator.");

        if (!RemediationInstanceGuard.CanTransition(
                instance.Status,
                RemediationInstanceStatus.Approved,
                out string? transitionError))
        {
            return Failed(transitionError ?? "Invalid remediation instance transition.");
        }

        // Approval must bind to a completed preflight and a concrete stored
        // SQL rowversion, not just the caller's read of the current status.
        if (instance.PreflightSnapshotId is null ||
            string.IsNullOrWhiteSpace(instance.PreflightResultJson))
            return Failed("Preflight evidence is required for approval.");

        if (!RemediationInstancePreflightEvaluator.MatchesRecordedTarget(instance.PreflightResultJson, instance.CloudResourceId))
            return Failed("The current target requires fresh, target-bound preflight evidence. Create a new instance and preflight it.");

        if (instance.RowVersion is not { Length: 8 })
            return Failed("A current remediation rowversion is required for approval.");

        DateTime utcNow;
        if (operationalReview is not null)
        {
            if (operationalReviewClock?.GetUtcNow() is not DateTimeOffset reviewNow || reviewNow >= operationalReview.Marker.ReviewBeforeUtc)
                return Failed("The operational plan review window has expired.");

            utcNow = reviewNow.UtcDateTime;
        }
        else
        {
            utcNow = TimeProvider.System.UtcNowDateTime();
        }
        string actorKey = approverActorKey.Trim();

        RemediationInstanceRecord updated = CloneInstance(
            instance,
            status: RemediationInstanceStatus.Approved,
            approvedByActorKey: actorKey,
            approvedUtc: utcNow,
            updatedUtc: utcNow);

        // This records *which frozen pattern/preflight was approved*, without
        // fabricating an approved FND-015 forward/inverse execution plan.
        string preflightSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(instance.PreflightResultJson)));
        string provenanceJson = JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0.0",
            kind = "remediation-instance-approval-provenance",
            instanceId,
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            instance.FindingId,
            instance.PatternId,
            instance.PatternVersionId,
            instance.FrozenPatternVersion,
            instance.PreflightSnapshotId,
            preflightResultSha256 = preflightSha256,
            expectedRowVersion = Convert.ToHexString(instance.RowVersion).ToLowerInvariant(),
            approvedByActorKey = actorKey,
            approvedUtc = utcNow,
        }, AuditJsonSerializationOptions.Instance);

        if (operationalReview is not null)
        {
            var json = System.Text.Json.Nodes.JsonNode.Parse(provenanceJson)!.AsObject();
            json["operationalReview"] = JsonSerializer.SerializeToNode(operationalReview, AuditJsonSerializationOptions.Instance);
            provenanceJson = json.ToJsonString(AuditJsonSerializationOptions.Instance);
        }

        RemediationEvidenceRecord approvalEvidence = new()
        {
            EvidenceId = Guid.NewGuid(),
            InstanceId = instanceId,
            TenantId = scope.TenantId,
            Phase = RemediationEvidencePhase.Approval,
            PayloadJson = provenanceJson,
            ActorKey = actorKey,
            CorrelationId = $"remediation-instance-approval:{instanceId:N}",
            CreatedUtc = utcNow,
        };

        if (operationalReview is not null)
        {
            OperationalPlanReviewIntent reviewIntent = operationalReview.Emergency is null
                ? OperationalPlanReviewIntent.Approve
                : OperationalPlanReviewIntent.EmergencyApprove;
            (CurrentOperationalPlan? finalPlan, _) = await ResolveOperationalPlanAsync(
                scope,
                operationalReview.Marker.PlanId,
                actorKey,
                reviewIntent,
                operationalReview.Emergency,
                cancellationToken);
            if (finalPlan is null
                || finalPlan.Pin.PlanId != operationalReview.Marker.PlanId
                || finalPlan.Pin.PlanSha256 != operationalReview.Marker.PlanSha256
                || finalPlan.Pin.DossierSha256 != operationalReview.Marker.DossierSha256)
                return Failed("operational-approval-preconditions-no-longer-hold");

            await CommitOperationalApprovalWithRequiredAuditAsync(
                scope,
                ToMutation(updated),
                approvalEvidence,
                operationalReview,
                cancellationToken);
        }
        else
        {
            await instanceRepository.CommitApprovalInScopeAsync(
                scope.ToProjectScopeKey(), ToMutation(updated), approvalEvidence, cancellationToken);
        }

        return Succeeded(instanceId, RemediationInstanceStatus.Approved);
    }

    public async Task<RemediationInstanceOperationResult> AssignWaveAsync(
        ScopeContext scope,
        Guid instanceId,
        Guid waveId,
        string actorKey,
        CancellationToken cancellationToken = default)
    {
        RemediationInstanceRecord? instance = await RequireInstance(scope, instanceId, cancellationToken);

        if (instance is null)
            return Failed("Remediation instance was not found.");

        if (OperationalPlanReviewBinding.Read(instance.PreflightResultJson).Managed)
            return Failed("Operational plan review does not grant legacy wave assignment or execution.");

        RemediationInstanceOperationResult? sealedManifestFailure =
            await TryEnsureSealedManifestForFindingAsync(scope, instance.FindingId, cancellationToken);

        if (sealedManifestFailure is not null)
            return sealedManifestFailure;

        if (instance.Status != RemediationInstanceStatus.Approved)
            return Failed("Only approved instances may be assigned to a wave.");

        if (waveId == Guid.Empty)
            return Failed("WaveId is required.");

        if (!RemediationInstanceGuard.CanTransition(
                instance.Status,
                RemediationInstanceStatus.WaveAssigned,
                out string? transitionError))
        {
            return Failed(transitionError ?? "Invalid remediation instance transition.");
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        RemediationInstanceRecord updated = CloneInstance(
            instance,
            status: RemediationInstanceStatus.WaveAssigned,
            waveId: waveId,
            updatedUtc: utcNow);

        await instanceRepository.UpdateInScopeAsync(scope.ToProjectScopeKey(), ToMutation(updated), cancellationToken);

        return Succeeded(instanceId, RemediationInstanceStatus.WaveAssigned);
    }

    public async Task<RemediationInstanceOperationResult> ExecuteAsync(
        ScopeContext scope,
        Guid instanceId,
        Guid inventorySnapshotId,
        string actorKey,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        RemediationInstanceRecord? instance = await RequireInstance(scope, instanceId, cancellationToken);

        if (instance is null)
            return Failed("Remediation instance was not found.");

        if (OperationalPlanReviewBinding.Read(instance.PreflightResultJson).Managed)
            return Failed("Operational plan review does not grant legacy wave assignment or execution.");

        if (instance.Status != RemediationInstanceStatus.WaveAssigned)
            return Failed("Only wave-assigned instances may be executed.");

        if (string.IsNullOrWhiteSpace(correlationId))
            return Failed("CorrelationId is required.");

        AzureInventorySnapshotRecord? snapshot = inventorySnapshotId == Guid.Empty ? null
            : await snapshotRepository.TryGetBySnapshotIdAsync(scope, inventorySnapshotId, cancellationToken);
        RemediationInstanceOperationResult? evidenceFailure =
            await ValidateExecutionEvidenceAsync(scope, instance.FindingId, snapshot, cancellationToken);
        if (evidenceFailure is not null)
            return evidenceFailure;

        if (!await MatchesApprovedExecutionInputAsync(scope, instance, snapshot!, cancellationToken))
            return Failed("Execution requires the original approved preflight and its latest captured evidence. Create a new instance for fresh preflight and approval.");

        RemediationPatternVersionRecord? version = await LoadFrozenVersionAsync(scope.TenantId, instance, cancellationToken);

        if (version is null)
            return Failed("Frozen remediation pattern version was not found.");

        if (!RemediationInstanceGuard.TryParsePatternContent(version, out RemediationPatternVersionContent? content, out string? parseError))
            return Failed(parseError ?? "Invalid remediation pattern content.");

        if (!RemediationInstanceGuard.CanTransition(instance.Status, RemediationInstanceStatus.Executed, out string? transitionError))
            return Failed(transitionError ?? "Invalid remediation instance transition.");

        string executeResultPayload;

        if (instance.AutomationLevel is RemediationAutomationLevel.SemiAutomated
            or RemediationAutomationLevel.Automated)
        {
            AdvisoryTerraformRepresentationResult advisory;
            try
            {
                advisory = await advisoryTerraformService.TryBuildFromSnapshotAsync(
                    scope,
                    inventorySnapshotId,
                    aztfexportAvailable: false,
                    cancellationToken);
            }
            catch (ConflictException ex)
            {
                return Failed(ex.Message);
            }

            if (!advisory.Succeeded)
                return Failed(advisory.ErrorMessage ?? "The execution advisory could not be built.");

            executeResultPayload = JsonSerializer.Serialize(new
            {
                result = "emitted",
                advisoryOnly = true,
                advisorySucceeded = advisory.Succeeded,
                advisoryError = advisory.ErrorMessage,
                contentHashSha256 = Convert.ToHexString(advisory.ContentHashSha256),
            });
        }
        else
        {
            executeResultPayload = JsonSerializer.Serialize(new
            {
                result = "emitted",
                mode = "manual-checklist",
                runbookRef = content?.Execution?.RunbookRef,
            });
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        await AppendEvidenceAsync(
            scope,
            instanceId,
            RemediationEvidencePhase.Before,
            JsonSerializer.Serialize(new { inventorySnapshotId, instance.Status }),
            actorKey,
            correlationId,
            utcNow,
            cancellationToken);

        object executeRequest = new
        {
            mode = instance.AutomationLevel.ToString(),
            advisoryOnly = true,
            patternKey = instance.PatternKey,
            frozenVersion = instance.FrozenPatternVersion,
        };

        await AppendEvidenceAsync(
            scope,
            instanceId,
            RemediationEvidencePhase.ExecuteRequest,
            JsonSerializer.Serialize(executeRequest),
            actorKey,
            correlationId,
            utcNow,
            cancellationToken);

        await AppendEvidenceAsync(
            scope,
            instanceId,
            RemediationEvidencePhase.ExecuteResult,
            executeResultPayload,
            actorKey,
            correlationId,
            utcNow,
            cancellationToken);

        RemediationInstanceRecord updated = CloneInstance(
            instance,
            status: RemediationInstanceStatus.Executed,
            executionSnapshotId: inventorySnapshotId,
            executedUtc: utcNow,
            updatedUtc: utcNow);

        await instanceRepository.UpdateInScopeAsync(scope.ToProjectScopeKey(), ToMutation(updated), cancellationToken);

        await LogAuditAsync(scope, actorKey, AuditEventTypes.RemediationInstanceExecuted, instanceId, cancellationToken);

        return Succeeded(instanceId, RemediationInstanceStatus.Executed);
    }

    public async Task<RemediationInstanceOperationResult> AttestChangeImplementedAsync(
        ScopeContext scope,
        Guid instanceId,
        string actorKey,
        CancellationToken cancellationToken = default)
    {
        RemediationInstanceRecord? instance = await RequireInstance(scope, instanceId, cancellationToken);

        if (instance is null)
            return Failed("Remediation instance was not found.");

        RemediationInstanceOperationResult? sealedManifestFailure =
            await TryEnsureSealedManifestForFindingAsync(scope, instance.FindingId, cancellationToken);

        if (sealedManifestFailure is not null)
            return sealedManifestFailure;

        if (instance.Status != RemediationInstanceStatus.Executed)
            return Failed("Only executed instances may attest that the change was implemented.");

        if (string.IsNullOrWhiteSpace(actorKey))
            return Failed("ActorKey is required.");

        if (!RemediationInstanceGuard.CanTransition(
                instance.Status,
                RemediationInstanceStatus.ChangeImplemented,
                out string? transitionError))
        {
            return Failed(transitionError ?? "Invalid remediation instance transition.");
        }

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();
        RemediationInstanceRecord updated = CloneInstance(
            instance,
            status: RemediationInstanceStatus.ChangeImplemented,
            changeImplementedUtc: utcNow,
            updatedUtc: utcNow);

        await instanceRepository.UpdateInScopeAsync(scope.ToProjectScopeKey(), ToMutation(updated), cancellationToken);

        return Succeeded(instanceId, RemediationInstanceStatus.ChangeImplemented);
    }

    public async Task<RemediationInstanceOperationResult> VerifyAsync(
        ScopeContext scope,
        Guid instanceId,
        Guid verificationSnapshotId,
        string actorKey,
        CancellationToken cancellationToken = default)
    {
        RemediationInstanceRecord? instance = await RequireInstance(scope, instanceId, cancellationToken);

        if (instance is null)
            return Failed("Remediation instance was not found.");

        RemediationInstanceOperationResult? sealedManifestFailure =
            await TryEnsureSealedManifestForFindingAsync(scope, instance.FindingId, cancellationToken);

        if (sealedManifestFailure is not null)
            return sealedManifestFailure;

        if (instance.Status != RemediationInstanceStatus.ChangeImplemented)
            return Failed("Only change-implemented instances may be verified.");

        if (instance.ExecutionSnapshotId is null)
            return Failed("Execution snapshot is required before verification.");

        if (instance.ChangeImplementedUtc is null)
            return Failed("Change implementation attestation time is required before verification.");

        AzureInventorySnapshotRecord? executionHeader =
            await snapshotRepository.TryGetBySnapshotIdAsync(scope, instance.ExecutionSnapshotId.Value, cancellationToken);

        if (executionHeader is null)
            return Failed("Execution inventory snapshot was not found.");

        RemediationPatternVersionRecord? version = await LoadFrozenVersionAsync(scope.TenantId, instance, cancellationToken);

        if (version is null)
            return Failed("Frozen remediation pattern version was not found.");

        if (!RemediationInstanceGuard.TryParsePatternContent(version, out RemediationPatternVersionContent? content, out string? parseError))
            return Failed(parseError ?? "Invalid remediation pattern content.");

        AzureInventorySnapshotDetailReadModel? verificationSnapshot =
            await RemediationInstanceVerificationSnapshotReader.TryLoadVerificationSnapshotAsync(
                snapshotRepository,
                scope,
                verificationSnapshotId,
                instance.CloudResourceId,
                cancellationToken);

        if (verificationSnapshot is null)
            return Failed("Verification inventory snapshot was not found.");

        RemediationPathNarrative? pathNarrative =
            RemediationPathNarrativeJson.TryDeserialize(instance.PathNarrativeJson);

        RemediationPathVerificationContext? pathVerificationContext = null;

        PathAnalysisEvidenceRecordV1? pathAnalysisEvidence = null;
        RemediationPathVerificationPrepareResult? pilotPathPrepared = null;

        if (pathNarrative is not null)
        {
            pilotPathPrepared = await RemediationPathVerificationContextFactory.TryPrepareAsync(
                scope,
                pathNarrative,
                verificationSnapshot,
                pathRepository,
                _pilotIngressCoverageReceiptReader,
                _pilotIngressExecutionOptions,
                cancellationToken);

            pathVerificationContext = pilotPathPrepared?.Context
                                      ?? new RemediationPathVerificationContext
                                      {
                                          PathAnalysisCompleted = false,
                                          SourcePathCanonicalHash = Convert.FromHexString(pathNarrative.CanonicalHopHashHex),
                                          VerificationSnapshotPaths = [],
                                      };
        }

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();
        OperationalSecurityFindingRecord? advisoryFinding =
            await operationalFindingRepository.TryGetByIdInScopeAsync(projectScope, instance.FindingId, cancellationToken);
        IReadOnlyList<OperationalSecurityFindingMetadataRecord> findingMetadata = [];

        if (advisoryFinding is not null
            || NsgChangeRemediationPatternKeys.IsNsgChangePattern(instance.PatternKey))
        {
            findingMetadata =
                await operationalFindingRepository.ListMetadataByFindingInScopeAsync(
                    projectScope, instance.FindingId, cancellationToken);
        }

        AdvisoryRemediationEvidence? advisory = null;
        if (advisoryFinding is not null)
        {
            OperationalSecurityFindingMetadataRecord? advisoryRow = findingMetadata.FirstOrDefault(
                row => AdvisoryRemediationEvidence.IsMetadataKey(row.MetadataKey));

            if (advisoryRow is not null)
            {
                advisory = AdvisoryRemediationEvidence.Parse(advisoryRow.MetadataValue);
                if (advisory is null || advisoryFinding.CloudResourceId != instance.CloudResourceId)
                    return Failed("Advisory evidence is invalid or does not match the remediation deployment.");
            }
        }

        RemediationInstanceVerificationResult verification = RemediationInstanceVerificationEvaluator.Evaluate(
            instance,
            content!,
            verificationSnapshot,
            instance.ExecutionSnapshotId.Value,
            executionHeader.CapturedUtc,
            pathNarrative,
            pathVerificationContext,
            changeImplementedUtc: instance.ChangeImplementedUtc,
            advisory: advisory,
            advisoryObservedUtc: advisoryFinding?.LastObservedUtc,
            advisoryFindingPayloadHash: advisory is not null && advisoryFinding is not null
                ? Convert.ToHexString(advisoryFinding.PayloadHashSha256)
                : null);

        bool pathHashAbsentPassed = pathNarrative is not null
                                    && RemediationInstanceVerificationEvaluator.TryEvaluatePathHashAbsentQuery(
                                        pathNarrative.CanonicalHopHashHex,
                                        pathNarrative,
                                        pathVerificationContext,
                                        verificationSnapshot,
                                        instance.CloudResourceId,
                                        out _);

        if (pathNarrative is not null && pilotPathPrepared is not null)
        {
            SecurityEvidencePathRecord? path =
                await pathRepository.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), pathNarrative.PathId, cancellationToken);

            if (path is not null)
            {
                IReadOnlyList<SecurityEvidencePathHopRecord> hops =
                    await pathRepository.ListHopsByPathInScopeAsync(
                        scope.ToProjectScopeKey(), pathNarrative.PathId, cancellationToken);

                DateTime observationUtc = verificationSnapshot.Header.CapturedUtc ?? TimeProvider.System.UtcNowDateTime();

                pathAnalysisEvidence = PathAnalysisEvidenceAssembler.Assemble(
                    scope,
                    instance.FindingId,
                    path,
                    hops,
                    instance.CloudResourceId,
                    verificationSnapshot.Header.SnapshotId,
                    observationUtc,
                    pilotPathPrepared.Coverage,
                    pilotPathPrepared.Job,
                    pathHashAbsentPassed,
                    PilotIngressPathAnalysisCompletionEvaluator.IsFresh(pilotPathPrepared.Coverage));
            }
        }

        PilotTicketClosureDecisionV1? pilotClosureDecision = null;

        if (pathNarrative is not null && pathAnalysisEvidence is not null)
        {
            PilotIngressPathIdentityV1 originalIdentity = pathAnalysisEvidence.IngressPathIdentity;
            DateTime utcNowForDecision = TimeProvider.System.UtcNowDateTime();
            pilotClosureDecision = EvaluatePilotClosure(
                instance,
                originalIdentity,
                pathAnalysisEvidence,
                verification.Passed,
                executionHeader.CapturedUtc,
                verificationSnapshot.Header.CapturedUtc,
                utcNowForDecision);
        }

        bool allowAutomaticDispositionClose =
            pilotClosureDecision is null || pilotClosureDecision.AutomaticClosureAllowed;

        string verificationResultJson = PilotIngressVerificationResultJson.Augment(
            verification.ResultJson,
            pathAnalysisEvidence,
            pilotClosureDecision);

        if (NsgChangeRemediationPatternKeys.IsNsgChangePattern(instance.PatternKey))
        {
            NsgChangeRemediationEvidenceV1? supplemental = TryLoadNsgSupplementalEvidence(findingMetadata);
            bool? ruleReadback = NsgChangeRemediationEvidenceAssembler.PatternUsesInventoryRuleReadback(content)
                ? verification.Passed
                : null;
            NsgChangeRemediationEvidenceV1 assembled = NsgChangeRemediationEvidenceAssembler.Assemble(supplemental, ruleReadback);
            NsgChangeRemediationVerificationVerdictV1 nsgVerdict =
                NsgChangeRemediationVerificationEvaluator.Evaluate(assembled);
            DateTime nsgDecisionUtc = TimeProvider.System.UtcNowDateTime();
            NsgSessionContainmentClosureDecisionV1 containmentClosure = new NsgSessionContainmentFindingClosureGate().Evaluate(
                instance.FindingId,
                instance.InstanceId,
                nsgVerdict,
                verification.Passed,
                nsgDecisionUtc);
            verificationResultJson = NsgChangeRemediationVerificationResultJson.Augment(
                verificationResultJson,
                nsgVerdict,
                containmentClosure);
            allowAutomaticDispositionClose = allowAutomaticDispositionClose && containmentClosure.AutomaticClosureAllowed;
        }

        verification = new RemediationInstanceVerificationResult
        {
            Passed = verification.Passed,
            Failures = verification.Failures,
            ResultJson = verificationResultJson,
        };

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        RemediationInstanceStatus nextStatus = verification.Passed
            ? RemediationInstanceStatus.Verified
            : RemediationInstanceStatus.VerificationFailed;

        if (!RemediationInstanceGuard.CanTransition(instance.Status, nextStatus, out string? transitionError))
            return Failed(transitionError ?? "Invalid remediation instance transition.");

        RemediationInstanceRecord updated = CloneInstance(
            instance,
            status: nextStatus,
            verificationSnapshotId: verificationSnapshotId,
            verificationResultJson: verification.ResultJson,
            verifiedUtc: utcNow,
            updatedUtc: utcNow);

        RemediationEvidenceRecord verificationEvidence = new()
        {
            EvidenceId = Guid.NewGuid(),
            InstanceId = instanceId,
            TenantId = scope.TenantId,
            Phase = RemediationEvidencePhase.Verify,
            PayloadJson = verification.ResultJson,
            ActorKey = actorKey.Trim(),
            CorrelationId = instance.InstanceId.ToString("N"),
            CreatedUtc = utcNow,
        };

        await instanceRepository.CommitVerificationInScopeAsync(
            scope.ToProjectScopeKey(), ToMutation(updated), verificationEvidence, cancellationToken);

        // A failed check leaves the control unevidenced: do not insert a row and do not delete an older one.
        if (!verification.Passed)
            return Blocked(verification.Failures.ToArray());

        RemediationInstanceOperationResult? associationFailure =
            await TryWriteVerifiedAssociationAsync(scope, instance, updated);

        if (associationFailure is not null)
            return associationFailure;

        if (advisory is not null && advisoryFinding is not null && allowAutomaticDispositionClose && verification.Passed)
        {
            // Exact-revision compare-and-set: verified instance evidence stays historical
            // if a newer advisory or observation arrived during verification.
            await operationalFindingRepository.TryCloseVerifiedAdvisoryInScopeAsync(
                projectScope, advisoryFinding, instanceId, verificationSnapshotId,
                verificationSnapshot.Header.CapturedUtc!.Value, utcNow, CancellationToken.None);
        }

        return Succeeded(instanceId, nextStatus);
    }

    private async Task<RemediationInstanceOperationResult?> TryWriteVerifiedAssociationAsync(
        ScopeContext scope,
        RemediationInstanceRecord beforeVerify,
        RemediationInstanceRecord verified)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(beforeVerify);
        ArgumentNullException.ThrowIfNull(verified);

        if (verified.ControlId is not Guid controlId || controlId == Guid.Empty)
            return null;

        if (verified.VerificationSnapshotId is not Guid verificationSnapshotId || verificationSnapshotId == Guid.Empty)
            return null;

        VerifiedRemediationControlAssociationRecord association = CreateAssociation(
            scope,
            verified,
            controlId,
            verificationSnapshotId);

        try
        {
            // The verified state has already been saved, so finish writing its evidence link.
            await _associationRepository.UpsertAsync(scope.ToProjectScopeKey(), association, CancellationToken.None);
            return null;
        }
        catch (Exception writeFailure) when (writeFailure is not OperationCanceledException)
        {
            // The instance row is already Verified. Put it back so a passed check cannot
            // remain verified when the association statement did not save.
            await RestoreInstanceAfterAssociationFailureAsync(
                scope, beforeVerify, verified, writeFailure);
            return Failed("Verified remediation association could not be saved.");
        }
    }

    private async Task RestoreInstanceAfterAssociationFailureAsync(
        ScopeContext scope,
        RemediationInstanceRecord beforeVerify,
        RemediationInstanceRecord verified,
        Exception writeFailure)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(beforeVerify);
        ArgumentNullException.ThrowIfNull(verified);
        ArgumentNullException.ThrowIfNull(writeFailure);

        try
        {
            // SQL generates a NEW rowversion for the successful verification
            // commit. The version read before verification is now stale.
            // Reread in the same trusted scope, compare every mutable field
            // to the exact just-verified state, then CAS its current token.
            // Never overwrite a concurrent change that happened meanwhile.
            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            RemediationInstanceRecord? current = await instanceRepository.TryGetByIdInScopeAsync(
                projectScope, verified.InstanceId, CancellationToken.None);
            if (current?.RowVersion is not { Length: 8 }
                || current.Status != RemediationInstanceStatus.Verified
                || current.InstanceId != verified.InstanceId
                || current.TenantId != verified.TenantId
                || current.WorkspaceId != verified.WorkspaceId
                || current.ProjectId != verified.ProjectId
                || (ToMutation(current) with { ExpectedRowVersion = null })
                    != (ToMutation(verified) with { ExpectedRowVersion = null }))
            {
                throw new InvalidOperationException(
                    "Verified instance was modified before association-failure recovery.");
            }

            await instanceRepository.UpdateInScopeAsync(
                projectScope,
                ToMutation(beforeVerify) with { ExpectedRowVersion = current.RowVersion },
                CancellationToken.None);
        }
        catch (Exception restoreFailure)
        {
            throw new AggregateException(
                "Verified remediation association could not be saved, and the instance could not be restored.",
                writeFailure,
                restoreFailure);
        }
    }

    private static VerifiedRemediationControlAssociationRecord CreateAssociation(
        ScopeContext scope,
        RemediationInstanceRecord verified,
        Guid controlId,
        Guid verificationSnapshotId)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(verified);

        return new VerifiedRemediationControlAssociationRecord
        {
            AssociationId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            InstanceId = verified.InstanceId,
            VerificationSnapshotId = verificationSnapshotId,
            ControlId = controlId,
            AssessmentId = verified.AssessmentId is Guid assessmentId && assessmentId != Guid.Empty
                ? assessmentId
                : null,
            CreatedUtc = verified.UpdatedUtc,
            UpdatedUtc = verified.UpdatedUtc,
        };
    }

    public async Task<RemediationInstanceOperationResult> CloseAsync(
        ScopeContext scope,
        Guid instanceId,
        string actorKey,
        CancellationToken cancellationToken = default)
    {
        RemediationInstanceRecord? instance = await RequireInstance(scope, instanceId, cancellationToken);

        if (instance is null)
            return Failed("Remediation instance was not found.");

        RemediationInstanceOperationResult? sealedManifestFailure =
            await TryEnsureSealedManifestForFindingAsync(scope, instance.FindingId, cancellationToken);

        if (sealedManifestFailure is not null)
            return sealedManifestFailure;

        if (instance.Status != RemediationInstanceStatus.Verified)
            return Failed("Only verified instances may be closed.");

        if (!RemediationInstanceGuard.CanTransition(instance.Status, RemediationInstanceStatus.Closed, out string? transitionError))
            return Failed(transitionError ?? "Invalid remediation instance transition.");

        if (!RemediationVerificationCloseAuthorization.TryAuthorizeAutomaticClose(
                instance.VerificationResultJson,
                out string? pilotCloseFailure))
            return Failed(pilotCloseFailure ?? "Automatic closure is not allowed for this remediation finding.");

        DateTime utcNow = TimeProvider.System.UtcNowDateTime();

        RemediationInstanceRecord updated = CloneInstance(
            instance,
            status: RemediationInstanceStatus.Closed,
            closedUtc: utcNow,
            updatedUtc: utcNow);

        // Retry the advisory close if verification was saved but the secondary finding write failed.
        // Only the already persisted, revision-bound proof can authorize this update.
        if (instance.VerificationSnapshotId is Guid snapshotId
            && instance.VerifiedUtc is DateTime verifiedUtc
            && TryReadAdvisoryVerificationCapture(instance.VerificationResultJson, out DateTime capturedUtc))
        {
            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            OperationalSecurityFindingRecord? finding = await operationalFindingRepository.TryGetByIdInScopeAsync(
                projectScope, instance.FindingId, cancellationToken);
            if (finding is not null
                && RemediationVerificationCloseAuthorization.TryAuthorizeAutomaticClose(instance.VerificationResultJson, out _))
                await operationalFindingRepository.TryCloseVerifiedAdvisoryInScopeAsync(
                    projectScope, finding, instanceId, snapshotId, capturedUtc, verifiedUtc, cancellationToken);
        }

        await instanceRepository.UpdateInScopeAsync(scope.ToProjectScopeKey(), ToMutation(updated), cancellationToken);

        await LogAuditAsync(scope, actorKey, AuditEventTypes.RemediationInstanceClosed, instanceId, cancellationToken);

        return Succeeded(instanceId, RemediationInstanceStatus.Closed);
    }

    private static bool TryReadAdvisoryVerificationCapture(string? json, out DateTime capturedUtc)
    {
        capturedUtc = default;
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement result = document.RootElement;
            return result.ValueKind == JsonValueKind.Object
                && result.TryGetProperty("advisoryFindingPayloadHash", out JsonElement hash)
                && hash.ValueKind == JsonValueKind.String
                && result.TryGetProperty("verificationCapturedUtc", out JsonElement capture)
                && capture.ValueKind == JsonValueKind.String
                && capture.TryGetDateTime(out capturedUtc);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private async Task<RemediationInstanceRecord?> RequireInstance(
        ScopeContext scope,
        Guid instanceId,
        CancellationToken cancellationToken) =>
        await instanceRepository.TryGetByIdInScopeAsync(
            scope.ToProjectScopeKey(),
            instanceId,
            cancellationToken);

    private async Task<RemediationInstanceOperationResult?> ValidateExecutionEvidenceAsync(
        ScopeContext scope,
        Guid findingId,
        AzureInventorySnapshotRecord? snapshot,
        CancellationToken cancellationToken)
    {
        const string unavailable = "Execution evidence is not available in the current scope.";
        if (snapshot is null || reconciliationRepository is null)
        {
            return Failed(unavailable);
        }

        IReadOnlyList<Guid> findingRuns =
            await RemediationInstanceSealedManifestHashGuard.ListFindingLinkedRunIdsAsync(
                findingId, scope, operationalFindingRepository, auditManualEvidenceRepository, cancellationToken);
        IReadOnlyList<Guid> snapshotRuns = await reconciliationRepository.ListRunIdsBySnapshotAsync(
            scope.TenantId, snapshot.SnapshotId, cancellationToken);
        List<Guid> runIds = findingRuns.Concat(snapshotRuns).Where(id => id != Guid.Empty).Distinct().ToList();

        // Authorize the whole set before touching any of its manifests.
        foreach (Guid runId in runIds)
        {
            if (runReadAccess is null || !await runReadAccess.CanReadRunAsync(scope, runId, cancellationToken))
                return Failed(unavailable);
        }

        try
        {
            await GovernanceDispositionSealedManifestGuard.EnsureDistinctRunsSealedManifestHashOrThrowAsync(
                runIds, scope, authorityQueryService, manifestHashService, cancellationToken);
            return null;
        }
        catch (ConflictException ex)
        {
            return Failed(ex.Message);
        }
    }

    private async Task<bool> MatchesApprovedExecutionInputAsync(
        ScopeContext scope,
        RemediationInstanceRecord instance,
        AzureInventorySnapshotRecord snapshot,
        CancellationToken ct)
    {
        if (instance.PreflightSnapshotId != snapshot.SnapshotId
            || string.IsNullOrWhiteSpace(instance.PreflightResultJson)
            || !RemediationInstancePreflightEvaluator.MatchesRecordedTarget(instance.PreflightResultJson, instance.CloudResourceId)
            || string.IsNullOrWhiteSpace(snapshot.SubscriptionId)
            || string.IsNullOrWhiteSpace(instance.ApprovedByActorKey))
            return false;

        IReadOnlyList<RemediationEvidenceRecord> evidence =
            await instanceRepository.ListEvidenceByInstanceInScopeAsync(scope.ToProjectScopeKey(), instance.InstanceId, ct);
        RemediationEvidenceRecord[] approvals = evidence.Where(e => e.Phase == RemediationEvidencePhase.Approval).Take(2).ToArray();
        if (approvals.Length != 1 || approvals[0].ActorKey != instance.ApprovedByActorKey)
            return false;

        ExecutionApprovalProof? proof;
        try
        {
            proof = JsonSerializer.Deserialize<ExecutionApprovalProof>(approvals[0].PayloadJson, AuditJsonSerializationOptions.Instance);
        }
        catch (JsonException)
        {
            return false;
        }

        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(instance.PreflightResultJson))).ToLowerInvariant();
        if (proof is null || proof.Kind != "remediation-instance-approval-provenance" || proof.SchemaVersion != "1.0.0"
            || proof.InstanceId != instance.InstanceId || proof.TenantId != scope.TenantId
            || proof.WorkspaceId != scope.WorkspaceId || proof.ProjectId != scope.ProjectId
            || proof.FindingId != instance.FindingId || proof.PatternId != instance.PatternId
            || proof.PatternVersionId != instance.PatternVersionId || proof.FrozenPatternVersion != instance.FrozenPatternVersion
            || proof.ApprovedByActorKey != instance.ApprovedByActorKey || proof.PreflightSnapshotId != snapshot.SnapshotId
            || proof.PreflightResultSha256 != hash)
            return false;

        var (latest, _) = await snapshotRepository.ListSnapshotsAsync(scope, 1, 1, snapshot.SubscriptionId, ct);
        return latest.Count == 1 && latest[0].SnapshotId == snapshot.SnapshotId;
    }

    private sealed record ExecutionApprovalProof(
        string SchemaVersion, string Kind, Guid InstanceId, Guid TenantId, Guid WorkspaceId, Guid ProjectId,
        Guid FindingId, Guid PatternId, Guid PatternVersionId, string FrozenPatternVersion, Guid PreflightSnapshotId,
        string PreflightResultSha256, string ApprovedByActorKey, OperationalPlanReviewBinding.Review? OperationalReview = null);

    private async Task<RemediationInstanceOperationResult?> TryEnsureSealedManifestForFindingAsync(
        ScopeContext scope,
        Guid findingId,
        CancellationToken cancellationToken)
    {
        try
        {
            await RemediationInstanceSealedManifestHashGuard.EnsureFindingLinkedRunSealedManifestHashOrThrowAsync(
                findingId,
                scope,
                operationalFindingRepository,
                auditManualEvidenceRepository,
                authorityQueryService,
                manifestHashService,
                cancellationToken);

            return null;
        }
        catch (ConflictException ex)
        {
            return Failed(ex.Message);
        }
    }

    private async Task<RemediationPatternVersionRecord?> LoadFrozenVersionAsync(
        Guid tenantId,
        RemediationInstanceRecord instance,
        CancellationToken cancellationToken) =>
        await patternRepository.TryGetVersionAsync(
            tenantId,
            instance.PatternId,
            instance.FrozenPatternVersion,
            cancellationToken);

    private async Task AppendEvidenceAsync(
        ScopeContext scope,
        Guid instanceId,
        RemediationEvidencePhase phase,
        string payloadJson,
        string actorKey,
        string correlationId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        RemediationEvidenceRecord evidence = new()
        {
            EvidenceId = Guid.NewGuid(),
            InstanceId = instanceId,
            TenantId = scope.TenantId,
            Phase = phase,
            PayloadJson = payloadJson,
            ActorKey = actorKey.Trim(),
            CorrelationId = correlationId.Trim(),
            CreatedUtc = utcNow,
        };

        await instanceRepository.InsertEvidenceInScopeAsync(
            scope.ToProjectScopeKey(),
            evidence,
            cancellationToken);
    }

    private async Task LogAuditAsync(
        ScopeContext scope,
        string actorKey,
        string eventType,
        Guid instanceId,
        CancellationToken cancellationToken)
    {
        await auditService.LogAsync(
            new AuditEvent
            {
                EventType = eventType,
                ActorUserId = actorKey.Trim(),
                ActorUserName = actorKey.Trim(),
                TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                DataJson = JsonSerializer.Serialize(
                    new { instanceId },
                    AuditJsonSerializationOptions.Instance),
            },
            cancellationToken);
    }

    private static RemediationInstanceRecord CloneInstance(
        RemediationInstanceRecord source,
        RemediationInstanceStatus? status = null,
        Guid? preflightSnapshotId = null,
        string? preflightResultJson = null,
        Guid? executionSnapshotId = null,
        Guid? verificationSnapshotId = null,
        Guid? waveId = null,
        string? verificationResultJson = null,
        string? approvedByActorKey = null,
        DateTime? approvedUtc = null,
        DateTime? executedUtc = null,
        DateTime? changeImplementedUtc = null,
        DateTime? verifiedUtc = null,
        DateTime? closedUtc = null,
        DateTime? updatedUtc = null) =>
        new()
        {
            InstanceId = source.InstanceId,
            TenantId = source.TenantId,
            WorkspaceId = source.WorkspaceId,
            ProjectId = source.ProjectId,
            FindingId = source.FindingId,
            PatternId = source.PatternId,
            PatternVersionId = source.PatternVersionId,
            PatternKey = source.PatternKey,
            FrozenPatternVersion = source.FrozenPatternVersion,
            AutomationLevel = source.AutomationLevel,
            Status = status ?? source.Status,
            CloudResourceId = source.CloudResourceId,
            PathId = source.PathId,
            PathNarrativeJson = source.PathNarrativeJson,
            AssessmentId = source.AssessmentId,
            ControlId = source.ControlId,
            PreflightSnapshotId = preflightSnapshotId ?? source.PreflightSnapshotId,
            ExecutionSnapshotId = executionSnapshotId ?? source.ExecutionSnapshotId,
            VerificationSnapshotId = verificationSnapshotId ?? source.VerificationSnapshotId,
            WaveId = waveId ?? source.WaveId,
            PreflightResultJson = preflightResultJson ?? source.PreflightResultJson,
            VerificationResultJson = verificationResultJson ?? source.VerificationResultJson,
            CreatedByActorKey = source.CreatedByActorKey,
            ApprovedByActorKey = approvedByActorKey ?? source.ApprovedByActorKey,
            CreatedUtc = source.CreatedUtc,
            UpdatedUtc = updatedUtc ?? source.UpdatedUtc,
            RowVersion = source.RowVersion,
            ApprovedUtc = approvedUtc ?? source.ApprovedUtc,
            ExecutedUtc = executedUtc ?? source.ExecutedUtc,
            ChangeImplementedUtc = changeImplementedUtc ?? source.ChangeImplementedUtc,
            VerifiedUtc = verifiedUtc ?? source.VerifiedUtc,
            ClosedUtc = closedUtc ?? source.ClosedUtc,
        };

    private static RemediationInstanceMutation ToMutation(RemediationInstanceRecord source) =>
        new()
        {
            ExpectedRowVersion = source.RowVersion,
            InstanceId = source.InstanceId,
            Status = source.Status,
            CloudResourceId = source.CloudResourceId,
            PathId = source.PathId,
            PathNarrativeJson = source.PathNarrativeJson,
            AssessmentId = source.AssessmentId,
            ControlId = source.ControlId,
            PreflightSnapshotId = source.PreflightSnapshotId,
            ExecutionSnapshotId = source.ExecutionSnapshotId,
            VerificationSnapshotId = source.VerificationSnapshotId,
            WaveId = source.WaveId,
            PreflightResultJson = source.PreflightResultJson,
            VerificationResultJson = source.VerificationResultJson,
            ApprovedByActorKey = source.ApprovedByActorKey,
            UpdatedUtc = source.UpdatedUtc,
            ApprovedUtc = source.ApprovedUtc,
            ExecutedUtc = source.ExecutedUtc,
            ChangeImplementedUtc = source.ChangeImplementedUtc,
            VerifiedUtc = source.VerifiedUtc,
            ClosedUtc = source.ClosedUtc,
        };

    private static RemediationInstanceOperationResult Succeeded(Guid instanceId, RemediationInstanceStatus status) =>
        new() { Succeeded = true, InstanceId = instanceId, Status = status };

    private static RemediationInstanceOperationResult Failed(string message) =>
        new() { Succeeded = false, ErrorMessage = message };

    private static RemediationInstanceOperationResult Blocked(params string[] blockers) =>
        new() { Succeeded = false, Blockers = blockers, ErrorMessage = blockers.FirstOrDefault() };
}
