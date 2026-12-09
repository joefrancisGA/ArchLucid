using System.Text.Json.Serialization;

using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public sealed class RemediationInstanceSummary
{
    public Guid InstanceId
    {
        get;
        init;
    }

    public Guid FindingId
    {
        get;
        init;
    }

    public string PatternKey
    {
        get;
        init;
    } = string.Empty;

    public RemediationInstanceStatus Status
    {
        get;
        init;
    }

    public RemediationAutomationLevel AutomationLevel
    {
        get;
        init;
    }

    public Guid? CloudResourceId
    {
        get;
        init;
    }

    public Guid? PathId
    {
        get;
        init;
    }

    public RemediationPathNarrative? PathNarrative
    {
        get;
        init;
    }

    public Guid? WaveId
    {
        get;
        init;
    }

    public Guid? PreflightSnapshotId
    {
        get;
        init;
    }

    public Guid? ExecutionSnapshotId
    {
        get;
        init;
    }

    public Guid? VerificationSnapshotId
    {
        get;
        init;
    }

    public DateTime CreatedUtc
    {
        get;
        init;
    }

    public DateTime UpdatedUtc
    {
        get;
        init;
    }
}

public sealed class RemediationInstanceEvidenceSummary
{
    public Guid EvidenceId
    {
        get;
        init;
    }

    public RemediationEvidencePhase Phase
    {
        get;
        init;
    }

    public string PayloadJson
    {
        get;
        init;
    } = string.Empty;

    public DateTime CreatedUtc
    {
        get;
        init;
    }
}

public sealed class RemediationInstanceDetail
{
    public RemediationInstanceSummary Instance
    {
        get;
        init;
    } = null!;

    public OperationalSecurityFindingRecord? Finding
    {
        get;
        init;
    }

    public RemediationPatternMatchResultRecord? ActiveMatch
    {
        get;
        init;
    }

    public IReadOnlyList<RemediationInstanceEvidenceSummary> Evidence
    {
        get;
        init;
    } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RemediationTimingAdvisory? TimingAdvisory { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RemediationDeploymentProofReadback? DeploymentProof { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DurableRemediationInstanceMilestone? DurableMilestoneAdvisory { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RemediationInstanceTerraformDeploymentTraceAdvisory? TerraformDeploymentTraceAdvisory { get; init; }

    public IReadOnlyList<VerifiedRemediationAssociationIdentifier> VerifiedRemediationAssociations
    {
        get;
        init;
    } = [];
}

public interface IRemediationInstanceQueryService
{
    Task<IReadOnlyList<RemediationInstanceSummary>> ListInstancesAsync(
        ScopeContext scope,
        Guid? cloudResourceId = null,
        Guid? findingId = null,
        CancellationToken cancellationToken = default);

    Task<RemediationInstanceDetail?> TryGetInstanceAsync(
        ScopeContext scope,
        Guid instanceId,
        CancellationToken cancellationToken = default);
}

public sealed class RemediationInstanceQueryService(
    IProjectScopedRemediationInstanceRepository instanceRepository,
    IProjectScopedOperationalSecurityFindingRepository findingRepository,
    IRemediationPatternMatchRepository matchRepository,
    IAuditManualEvidenceRepository auditManualEvidenceRepository,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    IVerifiedRemediationControlAssociationRepository associationRepository,
    IRemediationTimingAdvisoryReader? timingAdvice = null,
    IAzureInventorySnapshotRepository? inventory = null) : IRemediationInstanceQueryService
{
    private readonly IAuditManualEvidenceRepository _auditManualEvidenceRepository =
        auditManualEvidenceRepository ?? throw new ArgumentNullException(nameof(auditManualEvidenceRepository));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    private readonly IVerifiedRemediationControlAssociationRepository _associationRepository =
        associationRepository ?? throw new ArgumentNullException(nameof(associationRepository));

    public async Task<IReadOnlyList<RemediationInstanceSummary>> ListInstancesAsync(
        ScopeContext scope,
        Guid? cloudResourceId = null,
        Guid? findingId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        IReadOnlyList<RemediationInstanceRecord> instances;

        if (findingId is Guid scopedFindingId && scopedFindingId != Guid.Empty)
        {
            instances = await instanceRepository.ListByFindingIdInScopeAsync(
                scope.ToProjectScopeKey(),
                scopedFindingId,
                cancellationToken);

            if (cloudResourceId is Guid resourceId && resourceId != Guid.Empty)
            {
                instances = instances
                    .Where(item => item.CloudResourceId == resourceId)
                    .ToList();
            }
        }
        else if (cloudResourceId is Guid resourceId && resourceId != Guid.Empty)
        {
            const int pageSize = PaginationDefaults.MaxPageSize;
            ProjectScopeKey projectScope = scope.ToProjectScopeKey();
            List<RemediationInstanceRecord> resourceInstances = [];

            for (int page = PaginationDefaults.DefaultPage; ; page++)
            {
                (IReadOnlyList<RemediationInstanceRecord> items, int totalCount) =
                    await instanceRepository.ListByCloudResourceIdPagedInScopeAsync(
                        projectScope,
                        resourceId,
                        page,
                        pageSize,
                        cancellationToken);
                resourceInstances.AddRange(items);

                if (items.Count == 0 || (long)page * pageSize >= totalCount)
                    break;
            }

            instances = resourceInstances;
        }
        else
        {
            instances = await instanceRepository.ListByScopeAsync(scope.ToProjectScopeKey(), cancellationToken);
        }

        await RemediationInstanceSealedManifestHashGuard.EnsureDistinctFindingLinkedRunsSealedManifestHashOrThrowAsync(
            instances.Select(instance => instance.FindingId).ToList(),
            scope,
            findingRepository,
            _auditManualEvidenceRepository,
            _authorityQueryService,
            _manifestHashService,
            cancellationToken);

        return instances
            .OrderByDescending(item => item.UpdatedUtc)
            .Select(MapSummary)
            .ToList();
    }

    public async Task<RemediationInstanceDetail?> TryGetInstanceAsync(
        ScopeContext scope,
        Guid instanceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        RemediationInstanceRecord? instance =
            await instanceRepository.TryGetByIdInScopeAsync(
                scope.ToProjectScopeKey(),
                instanceId,
                cancellationToken);

        if (instance is null)
            return null;

        await RemediationInstanceSealedManifestHashGuard.EnsureFindingLinkedRunSealedManifestHashOrThrowAsync(
            instance.FindingId,
            scope,
            findingRepository,
            _auditManualEvidenceRepository,
            _authorityQueryService,
            _manifestHashService,
            cancellationToken);

        OperationalSecurityFindingRecord? finding =
            await findingRepository.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), instance.FindingId, cancellationToken);

        RemediationPatternMatchResultRecord? activeMatch =
            await matchRepository.TryGetActiveMatchInScopeAsync(
                scope.ToProjectScopeKey(),
                instance.FindingId,
                cancellationToken);

        IReadOnlyList<RemediationEvidenceRecord> evidence =
            await instanceRepository.ListEvidenceByInstanceInScopeAsync(
                scope.ToProjectScopeKey(),
                instanceId,
                cancellationToken);

        IReadOnlyList<VerifiedRemediationControlAssociationRecord> associations =
            await _associationRepository.ListByInstanceAsync(
                scope.ToProjectScopeKey(),
                instanceId,
                cancellationToken);

        RemediationInstanceSummary summary = MapSummary(instance);
        RemediationTimingAdvisory? timing = null;
        if (timingAdvice is not null && summary.InstanceId == instanceId && instanceId != Guid.Empty
            && summary.CloudResourceId is Guid targetId && targetId != Guid.Empty
            && instance.PatternVersionId != Guid.Empty
            && summary.PathNarrative is { RecommendedChange: var recommendation }
            && !string.IsNullOrWhiteSpace(recommendation))
        {
            timing = await timingAdvice.ReadAsync(scope.ToProjectScopeKey(), instanceId, targetId,
                instance.PatternVersionId, recommendation, cancellationToken);
        }

        RemediationDeploymentProofReadback? deploymentProof = inventory is null ? null :
            await RemediationDeploymentProofReader.ReadAsync(inventory, scope, instance, cancellationToken);

        AdvisoryRemediationEvidence? advisoryEvidence = null;

        if (finding is not null)
        {
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata =
                await findingRepository.ListMetadataByFindingInScopeAsync(
                    scope.ToProjectScopeKey(),
                    instance.FindingId,
                    cancellationToken);

            OperationalSecurityFindingMetadataRecord? advisoryRow = metadata?.FirstOrDefault(
                row => AdvisoryRemediationEvidence.IsMetadataKey(row.MetadataKey));

            if (advisoryRow is not null)
            {
                advisoryEvidence = AdvisoryRemediationEvidence.Parse(advisoryRow.MetadataValue);
            }
        }

        DateTimeOffset traceAsOfUtc = instance.VerifiedUtc.HasValue
            ? new(DateTime.SpecifyKind(instance.VerifiedUtc.Value, DateTimeKind.Utc), TimeSpan.Zero)
            : new(DateTime.SpecifyKind(instance.UpdatedUtc, DateTimeKind.Utc), TimeSpan.Zero);

        bool? inventoryObservedAllowBlobPublicAccess = inventory is null
            ? null
            : await RemediationInstanceInventoryControlPropertyReader.TryReadAllowBlobPublicAccessAsync(
                inventory,
                scope,
                instance,
                cancellationToken).ConfigureAwait(false);

        return new RemediationInstanceDetail
        {
            Instance = summary,
            TimingAdvisory = timing,
            DeploymentProof = deploymentProof,
            DurableMilestoneAdvisory = RemediationInstanceDurableMilestoneReader.TryRead(instance, deploymentProof),
            TerraformDeploymentTraceAdvisory = RemediationInstanceTerraformDeploymentTraceReader.TryRead(
                scope.ToProjectScopeKey(),
                instance,
                deploymentProof,
                advisoryEvidence,
                traceAsOfUtc,
                inventoryObservedAllowBlobPublicAccess),
            Finding = finding,
            ActiveMatch = activeMatch,
            Evidence = evidence
                .OrderBy(item => item.CreatedUtc)
                .Select(item => new RemediationInstanceEvidenceSummary
                {
                    EvidenceId = item.EvidenceId,
                    Phase = item.Phase,
                    PayloadJson = item.PayloadJson,
                    CreatedUtc = item.CreatedUtc,
                })
                .ToList(),
            VerifiedRemediationAssociations = associations
                .OrderByDescending(item => item.UpdatedUtc)
                .ThenBy(item => item.AssociationId)
                .Select(MapAssociation)
                .ToList(),
        };
    }

    private static VerifiedRemediationAssociationIdentifier MapAssociation(
        VerifiedRemediationControlAssociationRecord record) =>
        new()
        {
            AssociationId = record.AssociationId,
            InstanceId = record.InstanceId,
            VerificationSnapshotId = record.VerificationSnapshotId,
            ControlId = record.ControlId,
            AssessmentId = record.AssessmentId,
            CreatedUtc = record.CreatedUtc,
            UpdatedUtc = record.UpdatedUtc,
        };

    private static RemediationInstanceSummary MapSummary(RemediationInstanceRecord instance) =>
        new()
        {
            InstanceId = instance.InstanceId,
            FindingId = instance.FindingId,
            PatternKey = instance.PatternKey,
            Status = instance.Status,
            AutomationLevel = instance.AutomationLevel,
            CloudResourceId = instance.CloudResourceId,
            PathId = instance.PathId,
            PathNarrative = RemediationPathNarrativeJson.TryDeserialize(instance.PathNarrativeJson),
            WaveId = instance.WaveId,
            PreflightSnapshotId = instance.PreflightSnapshotId,
            ExecutionSnapshotId = instance.ExecutionSnapshotId,
            VerificationSnapshotId = instance.VerificationSnapshotId,
            CreatedUtc = instance.CreatedUtc,
            UpdatedUtc = instance.UpdatedUtc,
        };
}
