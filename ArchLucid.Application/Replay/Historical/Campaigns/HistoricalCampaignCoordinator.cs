using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>Opt-in operator capability. Never creates a current run, invokes providers, or mutates customer environments.</summary>
public sealed class HistoricalCampaignCoordinator(
    HistoricalImpactQuery impact, IHistoricalCampaignAuthority authority, IHistoricalCampaignStore store,
    IAnalysisRecoveryRepository leases, IArchLucidUnitOfWorkFactory transactions, IAuditService audit,
    IScopeContextProvider scopes, RecordedHistoricalReplay replay, TimeProvider time)
{
    public sealed record Batch(int Completed, int Outstanding, bool DeadlineExceeded);
    private readonly HistoricalCampaignPlanBuilder planner = new(impact, authority);
    private readonly HistoricalCampaignExecution execution = new(authority, replay, time);

    public async Task<Plan> AdmitAsync(ProjectScopeKey scope, Request request, CancellationToken ct)
    {
        EnsureActive(scope);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfEqual(request.Id, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(request.DefectId, Guid.Empty);

        if (request.ItemLimit is < 1 or > MaxItems || request.SourceLimit is < 1 or > MaxSources)
            throw new ArgumentOutOfRangeException(nameof(request));

        var authorization = await authority.AuthorizeAsync(scope, request.DefectId, ct);
        if (authorization is null || !IsIdentity(authorization.ActorId) || authorization.ActorId.Length > 128 ||
            authorization.Defect.Id != request.DefectId || !IsIdentity(authorization.Defect.CorrectedVersion) ||
            !IsDigest(authorization.Defect.CorrectedSha256) || !Enum.IsDefined(authorization.Defect.Severity))
            throw new UnauthorizedAccessException("An authorized confirmed defect and corrected revision are required.");

        if (await store.ReadAsync(scope, request.Id, ct) is { } prior)
            return MatchesAdmission(prior, request, authorization);

        DateTimeOffset now = time.GetUtcNow();
        if (request.DeadlineUtc <= now || request.DeadlineUtc > now.AddDays(7))
            throw new ArgumentOutOfRangeException(nameof(request), "A new campaign requires a future deadline within seven days.");

        using var admissionTime = new CancellationTokenSource(request.DeadlineUtc - now, time);
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(admissionTime.Token, ct);
        var token = bounded.Token;
        Plan plan = await planner.BuildAsync(scope, request, authorization, now, token);
        if (!await StillAuthorizedAsync(scope, plan, token))
            throw new UnauthorizedAccessException("Campaign authorization changed during planning.");

        await using var transaction = await transactions.CreateAsync(token);
        Admission result = await store.AdmitAsync(scope, plan, transaction, token);
        if (result == Admission.Conflict)
            throw new ConflictException("The campaign identifier is already bound to a different request.");

        if (result == Admission.Created)
            await AppendAuditAsync(scope, plan, AuditEventTypes.HistoricalCampaignAdmitted, new
            {
                plan.Request, plan.Defect, plan.SourceScanTruncated, plan.ItemSelectionTruncated, Count = plan.Items.Count
            }, transaction, token);

        await transaction.CommitAsync(token);
        if (result == Admission.Created)
            return plan;

        var concurrent = await store.ReadAsync(scope, request.Id, token)
            ?? throw new InvalidOperationException("Campaign write did not retain a plan.");
        return MatchesAdmission(concurrent, request, authorization);
    }

    /// <summary>Process a bounded batch in stored priority order. A new invocation resumes incomplete items.</summary>
    public async Task<Batch> RunBatchAsync(ProjectScopeKey scope, Guid campaignId, int take, CancellationToken ct)
    {
        EnsureActive(scope);
        ArgumentOutOfRangeException.ThrowIfEqual(campaignId, Guid.Empty);
        if (take is < 1 or > MaxItems)
            throw new ArgumentOutOfRangeException(nameof(take));

        var plan = await store.ReadAsync(scope, campaignId, ct)
            ?? throw new KeyNotFoundException("Campaign was not found in the authorized project.");
        if (!await StillAuthorizedAsync(scope, plan, ct))
            throw new UnauthorizedAccessException("Campaign no longer authorized.");

        var finished = (await store.ReadResultsAsync(scope, campaignId, ct)).Select(result => result.ItemId).ToHashSet();
        int completed = 0;
        foreach (var item in plan.Items.Where(item => !finished.Contains(item.Id)).Take(take))
        {
            ct.ThrowIfCancellationRequested();
            if (!await StillAuthorizedAsync(scope, plan, ct))
                break;
            if (await RunItemAsync(scope, plan, item, ct))
                completed++;
        }

        return new(completed, plan.Items.Count - finished.Count - completed, time.GetUtcNow() >= plan.Request.DeadlineUtc);
    }

    /// <summary>Returns only campaign metadata and authorized opaque references, never archived payloads.</summary>
    public async Task<(Plan Plan, IReadOnlyList<Result> Results)> InspectAsync(ProjectScopeKey scope, Guid campaignId, CancellationToken ct)
    {
        EnsureActive(scope);
        var plan = await store.ReadAsync(scope, campaignId, ct)
            ?? throw new KeyNotFoundException("Campaign was not found in the authorized project.");
        if (!await StillAuthorizedAsync(scope, plan, ct))
            throw new UnauthorizedAccessException("Campaign no longer authorized.");
        return (plan, await store.ReadResultsAsync(scope, campaignId, ct));
    }

    public sealed record CorrectionComparison(Guid OriginalAssessmentId, string OriginalDescriptorSha256,
        Guid VerifiedCorrectionReference, string CorrectedOutputSha256, string CorrectedImage,
        IReadOnlyList<string> ReusedStages, IReadOnlyList<string> RecomputedStages, DateTimeOffset VerifiedUtc,
        Guid? SupersessionApprovalId)
    {
        public bool IsApprovedSuccessor => SupersessionApprovalId.HasValue;
    }

    /// <summary>Read only the scoped comparison metadata. No archive payloads or storage credentials are returned.</summary>
    public async Task<CorrectionComparison?> ReadVerifiedCorrectionAsync(ProjectScopeKey scope, Guid campaignId,
        Guid originalAssessmentId, CancellationToken ct)
    {
        if (originalAssessmentId == Guid.Empty || campaignId == Guid.Empty)
            return null;

        var (plan, results) = await InspectAsync(scope, campaignId, ct);
        var items = plan.Items.Where(item => item.SourceId == originalAssessmentId).Take(2).ToArray();
        if (items.Length != 1)
            return null;

        var matching = results.Where(result => result.ItemId == items[0].Id).Take(2).ToArray();
        if (matching.Length != 1 || matching[0] is not
            { Disposition: Disposition.VerifiedRevalidation, DescriptorSha256: { } originalDigest,
                CorrectedOutputSha256: { } correctedDigest, CorrectionImage: { } image } result
            || !IsDigest(originalDigest) || !IsDigest(correctedDigest)
            || !IsIdentity(image) || !Guid.TryParseExact(result.OutputReference, "D", out Guid verifiedOutput)
            || verifiedOutput == Guid.Empty || verifiedOutput == originalAssessmentId)
            return null;

        // The results read may have crossed a revocation boundary. Do not consult the independent approval
        // provider on behalf of a caller whose campaign authorization has since been withdrawn.
        if (!await StillAuthorizedAsync(scope, plan, ct))
            throw new UnauthorizedAccessException("Campaign no longer authorized for this comparison.");
        ct.ThrowIfCancellationRequested();
        var approval = await authority.ReadApprovedSuccessorAsync(scope, campaignId, originalAssessmentId, verifiedOutput, ct);
        Guid? approvalId = approval is { } accepted && accepted.ApprovalId != Guid.Empty
            && accepted.Project == scope && accepted.CampaignId == campaignId
            && accepted.OriginalAssessmentId == originalAssessmentId && accepted.VerifiedCorrectionReference == verifiedOutput
            && string.Equals(accepted.OriginalDescriptorSha256, originalDigest, StringComparison.OrdinalIgnoreCase)
            && string.Equals(accepted.CorrectedOutputSha256, correctedDigest, StringComparison.OrdinalIgnoreCase)
            && accepted.ApprovedUtc.Offset == TimeSpan.Zero && accepted.ApprovedUtc >= result.RecordedUtc
            && accepted.ApprovedUtc <= time.GetUtcNow()
            ? accepted.ApprovalId : null;

        EnsureActive(scope);
        if (!await StillAuthorizedAsync(scope, plan, ct))
            throw new UnauthorizedAccessException("Campaign no longer authorized for this comparison.");
        ct.ThrowIfCancellationRequested();

        return new(originalAssessmentId, originalDigest, verifiedOutput, correctedDigest, image,
            Array.AsReadOnly((result.Reused ?? []).ToArray()),
            Array.AsReadOnly((result.Recomputed ?? []).ToArray()), result.RecordedUtc, approvalId);
    }

    public sealed record CorrectionHistory(Guid OriginalAssessmentId, Guid? LatestAssessmentId,
        string State, IReadOnlyList<CorrectionComparison> Comparisons);

    /// <summary>Read the current scoped correction chain without retaining files or modifying approvals.</summary>
    public async Task<CorrectionHistory> ReadCorrectionHistoryAsync(ProjectScopeKey scope, Guid originalAssessmentId,
        CancellationToken ct)
    {
        EnsureActive(scope);
        ArgumentOutOfRangeException.ThrowIfEqual(originalAssessmentId, Guid.Empty);
        ct.ThrowIfCancellationRequested();
        CorrectionHistory Incomplete() => new(originalAssessmentId, null, "incomplete", []);

        var evidence = await authority.ReadApprovedHistoryAsync(scope, originalAssessmentId, ct);
        if (evidence is null || !evidence.Complete || evidence.Project != scope ||
            evidence.OriginalAssessmentId != originalAssessmentId || !IsDigest(evidence.OriginalContentSha256)
            || !IsIdentity(evidence.EvidenceRevision)
            || evidence.Edges is not { Count: <= HistoricalCorrectionChainProjection.MaximumLinks })
            return Incomplete();

        var edges = evidence.Edges.ToArray();
        var links = new List<HistoricalCorrectionChainProjection.Link>(edges.Length);
        foreach (var edge in edges)
        {
            if (edge.CampaignId == Guid.Empty || edge.PredecessorAssessmentId == Guid.Empty ||
                !IsDigest(edge.PredecessorContentSha256))
                return Incomplete();

            CorrectionComparison? comparison;
            try
            {
                comparison = await ReadVerifiedCorrectionAsync(scope, edge.CampaignId, edge.PredecessorAssessmentId, ct);
            }
            catch (KeyNotFoundException)
            {
                return Incomplete();
            }
            if (comparison is not { IsApprovedSuccessor: true })
                return Incomplete();
            links.Add(new(scope, edge.PredecessorContentSha256, comparison));
        }

        var current = await authority.ReadApprovedHistoryAsync(scope, originalAssessmentId, ct);
        EnsureActive(scope);
        ct.ThrowIfCancellationRequested();
        if (current is null || current.Project != scope || current.OriginalAssessmentId != originalAssessmentId ||
            current.EvidenceRevision != evidence.EvidenceRevision || current.OriginalContentSha256 != evidence.OriginalContentSha256
            || !current.Complete || current.Edges is null || !edges.SequenceEqual(current.Edges))
            return Incomplete();

        // A history index can lag the approval store. A current index revision is
        // not a substitute for an independently current approval at the read boundary.
        for (int index = 0; index < links.Count; index++)
        {
            EnsureActive(scope);
            ct.ThrowIfCancellationRequested();
            var comparison = links[index].Comparison;
            Guid campaign = edges[index].CampaignId;
            var approval = await authority.ReadApprovedSuccessorAsync(scope, campaign, comparison.OriginalAssessmentId,
                comparison.VerifiedCorrectionReference, ct);
            if (approval is null || approval.ApprovalId != comparison.SupersessionApprovalId || approval.Project != scope
                || approval.CampaignId != campaign || approval.OriginalAssessmentId != comparison.OriginalAssessmentId
                || approval.VerifiedCorrectionReference != comparison.VerifiedCorrectionReference
                || !string.Equals(approval.OriginalDescriptorSha256, comparison.OriginalDescriptorSha256, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(approval.CorrectedOutputSha256, comparison.CorrectedOutputSha256, StringComparison.OrdinalIgnoreCase)
                || approval.ApprovedUtc.Offset != TimeSpan.Zero || approval.ApprovedUtc < comparison.VerifiedUtc
                || approval.ApprovedUtc > time.GetUtcNow())
                return Incomplete();
        }
        EnsureActive(scope);
        ct.ThrowIfCancellationRequested();

        var view = HistoricalCorrectionChainProjection.Project(scope, originalAssessmentId, evidence.OriginalContentSha256,
            links, coverageComplete: true);
        if ((view.Status is HistoricalCorrectionChainProjection.State.OriginalOnly or HistoricalCorrectionChainProjection.State.Resolved)
            && view.History.Count != links.Count)
            return Incomplete();

        string state = view.Status switch
        {
            HistoricalCorrectionChainProjection.State.OriginalOnly => "original-only",
            HistoricalCorrectionChainProjection.State.Resolved => "resolved",
            HistoricalCorrectionChainProjection.State.Ambiguous => "ambiguous",
            _ => "incomplete",
        };
        return new(view.Original, view.Latest, state, Array.AsReadOnly(view.History.Select(row => row.Comparison).ToArray()));
    }

    private async Task<bool> RunItemAsync(ProjectScopeKey scope, Plan plan, Item item, CancellationToken ct)
    {
        var key = new AnalysisRecoveryStageKey(scope, "historical-revalidation", plan.Request.Id, item.Id.ToString("N"));
        var version = AnalysisDependencyFingerprint.Digest(new { plan.Request, plan.Defect, Item = item });
        AnalysisRecoveryLease lease;
        try
        {
            lease = await AnalysisRecoveryLease.AcquireAsync(leases, key, version, 3, time, ct);
        }
        catch (AnalysisRecoveryLeaseLostException)
        {
            return false;
        }
        catch (AnalysisStageExecutionException error) when (error.Outcome == AnalysisStageOutcome.RetryExhausted)
        {
            return await PublishAsync(scope, plan, new(item.Id, Disposition.RetryExhausted, "attempt_limit_reached",
                time.GetUtcNow()), null, ct);
        }

        await using (lease)
        {
            if (lease.IsComplete)
                return false;

            TimeSpan left = plan.Request.DeadlineUtc - time.GetUtcNow();
            if (left <= TimeSpan.Zero)
                return await PublishAsync(scope, plan, new(item.Id, Disposition.DeadlineExceeded, "campaign_deadline_elapsed",
                    time.GetUtcNow()), lease, lease.Token);

            using var deadline = new CancellationTokenSource(left, time);
            using var bounded = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token, lease.Token);
            try
            {
                var result = await execution.RunAsync(scope, plan, item, bounded.Token);
                if (!await StillAuthorizedAsync(scope, plan, bounded.Token))
                    result = new(item.Id, Disposition.AuthorizationChanged, "campaign_authorization_changed", time.GetUtcNow());

                return await PublishAsync(scope, plan, result, lease, bounded.Token);
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested && !lease.Token.IsCancellationRequested)
            {
                return await PublishAsync(scope, plan, new(item.Id, Disposition.DeadlineExceeded, "campaign_deadline_elapsed",
                    time.GetUtcNow()), lease, lease.Token);
            }
            catch (Exception ex)
            {
                await lease.ReleaseAfterFailureAsync(ex, ct.IsCancellationRequested || lease.Token.IsCancellationRequested);
                if (ex is AnalysisRecoveryLeaseLostException || lease.Token.IsCancellationRequested && !ct.IsCancellationRequested)
                    return false;
                throw;
            }
        }
    }

    private async Task<bool> PublishAsync(ProjectScopeKey scope, Plan plan, Result result,
        AnalysisRecoveryLease? lease, CancellationToken ct)
    {
        await using var transaction = await transactions.CreateAsync(ct);
        if (!await store.AppendAsync(scope, plan.Request.Id, result, transaction, ct))
            return false;

        await AppendAuditAsync(scope, plan, AuditEventTypes.HistoricalCampaignItemCompleted, result, transaction, ct);
        if (result.Disposition != Disposition.VerifiedRevalidation)
            await AppendAuditAsync(scope, plan, AuditEventTypes.HistoricalCampaignItemEscalated,
                new { result.ItemId, result.Disposition, result.Reason }, transaction, ct);
        if (lease is not null)
            await lease.CompleteAsync(result.ItemId.ToString("D"), transaction, ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private Task AppendAuditAsync(ProjectScopeKey scope, Plan plan, string eventType, object data,
        IArchLucidUnitOfWork transaction, CancellationToken ct) =>
        audit.LogAsync(new AuditEvent
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            ActorUserId = plan.ActorId, ActorUserName = plan.ActorId, ExplicitActor = true, EventType = eventType,
            OccurredUtc = time.GetUtcNow().UtcDateTime, CorrelationId = plan.Request.Id.ToString("D"),
            DataJson = JsonSerializer.Serialize(data),
        }, transaction, ct);

    private async Task<bool> StillAuthorizedAsync(ProjectScopeKey scope, Plan plan, CancellationToken ct)
    {
        EnsureActive(scope);
        var evidence = await authority.AuthorizeAsync(scope, plan.Defect.Id, ct);
        return evidence is not null && evidence.ActorId == plan.ActorId && SameDefect(evidence.Defect, plan.Defect);
    }

    private void EnsureActive(ProjectScopeKey scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (scope != ProjectScopeKey.From(scopes.GetCurrentScope()))
            throw new UnauthorizedAccessException("Historical revalidation requires the active project.");
    }

    private static Plan MatchesAdmission(Plan plan, Request request, IHistoricalCampaignAuthority.AdmissionEvidence evidence) =>
        plan.Request == request && plan.ActorId == evidence.ActorId && SameDefect(plan.Defect, evidence.Defect)
            ? plan : throw new ConflictException("The campaign identifier is already bound to a different request.");

    private static bool SameDefect(Defect first, Defect second) =>
        AnalysisDependencyFingerprint.Digest(first) == AnalysisDependencyFingerprint.Digest(second);
}
