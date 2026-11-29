using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

using static ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceReconciliation;

/// <summary>Reconciles recorded property evidence without treating a configuration result as network reachability.</summary>
public sealed class ScopedEvidenceReconciler(
    IEvidenceValidationPipeline pipeline,
    EvidenceAuthorityRegistry authority,
    TimeProvider clock)
{
    private const int MaxAttempts = 3;
    private const int MaxRows = 256;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ProbeBudget = TimeSpan.FromSeconds(8);

    // Microsoft Learn, "Configure anonymous read access for containers and blobs":
    // the account AllowBlobPublicAccess setting can take up to 30 seconds to propagate.
    // This does not apply to other properties, providers, or the static website endpoint.
    private static readonly TimeSpan AzureAccountPropagation = TimeSpan.FromSeconds(30);

    public async Task<Result> ReconcileAsync(Request request, IReadOnlyList<VersionedAssertion> submitted,
        IReadOnlyEvidenceReconciliationProbe? probe = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(submitted);
        cancellationToken.ThrowIfCancellationRequested();
        var query = request.Authority;
        var empty = new ScopedEvidenceAssertions.Report(ScopedEvidenceAssertions.Status.InvalidBatch, [], []);

        if (query is null || query.AuthorizedBinding is null || query.Claim is null
            || request.Mode is not (Mode.Current or Mode.Historical) || query.AsOf == default
            || (request.Mode == Mode.Current && query.AsOf > clock.GetUtcNow()) || submitted.Count > MaxRows)
            return new(Outcome.NotTestable, Reason.InvalidRequest, query?.AsOf ?? default, null, empty, [], []);

        var original = Detect(query, submitted, cancellationToken);
        List<ScopedEvidenceAssertions.Report> followUp = [];
        List<string> dependencies = CollectDependencies(original, query).ToList();
        var receipts = TargetReceipts(original, query).Where(row => row.ObservedAt <= query.AsOf).ToArray();
        var active = receipts.Where(row => Covers(row, query.AsOf)).ToArray();
        var versions = VersionsFor(submitted, query);
        List<VersionStamp> stamps = StampVersions(TargetReceipts(original, query), versions).ToList();
        var change = ValidChange(request, versions, receipts);
        var activeVersions = active.Select(row => ReadVersion(row, versions)).Distinct(StringComparer.Ordinal).ToArray();
        bool activeDisagreement = active.Select(row => row.Value).Distinct(StringComparer.Ordinal).Skip(1).Any();
        bool staleVersionReported = change is not null && activeVersions.Contains(change.Before, StringComparer.Ordinal)
            && receipts.Any(after => ReadVersion(after, versions) == change.After
                && active.Any(before => ReadVersion(before, versions) == change.Before && before.Value != after.Value));
        bool versionUncertain = staleVersionReported
            || (activeDisagreement && (activeVersions.Length != 1 || activeVersions[0] is null));

        if (change is not null)
            dependencies.Add(change.EvidenceReference);

        if (change is not null && IsRecordedTransition(change, receipts, versions))
            return Finish(Outcome.TimeDependent, Reason.VerifiedConfigurationChange, query.AsOf);

        if (!versionUncertain)
        {
            var selected = authority.Assess(query, active);

            if (selected.IsResolved)
                return Selected(selected, query.AsOf);

            if (!activeDisagreement)
            {
                bool permissionDenied = original.Observations.Any(row => IsTarget(row, query)
                    && !row.Original.CollectionPermissionVerified);

                if (permissionDenied)
                    return Finish(Outcome.NotTestable, Reason.PermissionDenied, query.AsOf, authorityReason: selected.Reason);

                return Finish(active.Length == 0 ? Outcome.NotTestable : Outcome.Inconclusive,
                    active.Length == 0 ? Reason.MissingEvidence : Reason.AuthorityUnresolved, query.AsOf,
                    authorityReason: selected.Reason);
            }
        }

        bool pending = change is not null && IsAzureAccountAccess(query.Claim)
            && query.AsOf >= change.ChangedAt && query.AsOf - change.ChangedAt < AzureAccountPropagation
            && staleVersionReported;

        if (!pending || change is null)
            return Finish(Outcome.Inconclusive, versionUncertain ? Reason.ConflictingVersions : Reason.AuthorityUnresolved, query.AsOf);

        if (request.Mode == Mode.Historical || probe is null || clock.GetUtcNow() - query.AsOf > AzureAccountPropagation)
            return Finish(Outcome.Inconclusive, Reason.PropagationPending, query.AsOf);

        var probeEligibility = authority.Assess(query, []);

        if (probeEligibility.Reason != EvidenceAuthority.Reason.NoEligibleEvidence)
            return Finish(Outcome.NotTestable, Reason.AuthorityUnresolved, query.AsOf, authorityReason: probeEligibility.Reason);

        using var deadline = new CancellationTokenSource(ProbeBudget, clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        int attempts = 0;

        try
        {
            while (attempts < MaxAttempts)
            {
                var attemptTime = clock.GetUtcNow();
                var current = query with { AsOf = attemptTime };
                attempts++;
                ProbeRead read;

                try
                {
                    read = await probe.ReadAsync(request with { Authority = current }, linked.Token)
                        .WaitAsync(linked.Token).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                    read = new(ProbeStatus.RetryLater, []);
                }

                if (read.Status == ProbeStatus.PermissionDenied)
                    return Finish(Outcome.NotTestable, Reason.PermissionDenied, attemptTime, attempts: attempts);

                if (read.Status == ProbeStatus.Unavailable || read.Assertions is null || read.Assertions.Count > MaxRows)
                    return Finish(Outcome.NotTestable, Reason.MissingEvidence, attemptTime, attempts: attempts);

                if (read.Status == ProbeStatus.Observed)
                {
                    var observed = Detect(query, read.Assertions, linked.Token);
                    followUp.Add(observed);
                    dependencies.AddRange(CollectDependencies(observed, query));
                    var readVersions = VersionsFor(read.Assertions, query);
                    stamps.AddRange(StampVersions(TargetReceipts(observed, query), readVersions));
                    var at = clock.GetUtcNow();
                    var candidates = TargetReceipts(observed, current).Where(row => Covers(row, at)
                        && row.ObservedAt >= attemptTime && row.ObservedAt <= at).ToArray();

                    if (at - change.ChangedAt >= AzureAccountPropagation && candidates.Length > 0
                        && candidates.All(row => ReadVersion(row, readVersions) == change.After))
                    {
                        var selected = authority.Assess(current with { AsOf = at }, candidates);

                        if (selected.IsResolved)
                            return Selected(selected, at, attempts);
                    }
                }

                if (attempts < MaxAttempts)
                    await Task.Delay(RetryDelay, clock, linked.Token).ConfigureAwait(false);
            }
        }
        catch (UnauthorizedAccessException)
        {
            return Finish(Outcome.NotTestable, Reason.PermissionDenied, clock.GetUtcNow(), attempts: attempts);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            // The deadline applies even when the provider operation does not cooperate.
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Finish(Outcome.Inconclusive, Reason.RetryBudgetExhausted, clock.GetUtcNow(), attempts: attempts);

        Result Selected(EvidenceAuthority.Assessment selected, DateTimeOffset asOf, int attempts = 0)
        {
            dependencies.AddRange(selected.EvidenceReferences);
            return Finish(request.ExpectedValue is not null && request.ExpectedValue != selected.Value
                    ? Outcome.Refuted : Outcome.Resolved, Reason.AuthoritySelected, asOf, selected.Value, attempts, selected.Reason);
        }

        Result Finish(Outcome outcome, Reason reason, DateTimeOffset at, string? value = null, int attempts = 0,
            EvidenceAuthority.Reason? authorityReason = null) =>
            new(outcome, reason, at, value, original, Array.AsReadOnly(followUp.ToArray()),
                Array.AsReadOnly(dependencies.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray()),
                attempts, authorityReason)
            {
                Versions = Array.AsReadOnly(stamps.Distinct().OrderBy(row => row.EvidenceReference, StringComparer.Ordinal)
                    .ThenBy(row => row.ObservedAt).ToArray()),
                RecordedChange = change,
            };
    }

    private ScopedEvidenceAssertions.Report Detect(EvidenceAuthority.Query query,
        IReadOnlyList<VersionedAssertion> submitted, CancellationToken cancellationToken) =>
        pipeline.DetectContradictions(query.AuthorizedBinding,
            submitted.Where(row => row?.Assertion is { } assertion && assertion.Binding == query.AuthorizedBinding
                    && assertion.CloudResourceId == query.CloudResourceId)
                .Select(row => row.Assertion).ToArray(), cancellationToken);

    private static IEnumerable<EvidenceAuthority.EvidenceReceipt> TargetReceipts(
        ScopedEvidenceAssertions.Report report, EvidenceAuthority.Query query) =>
        report.Observations.Select(row => row.Canonical).OfType<EvidenceAuthority.EvidenceReceipt>()
            .Where(row => row.CloudResourceId == query.CloudResourceId && ClaimMatches(row.Claim, query.Claim));

    private static IEnumerable<string> CollectDependencies(ScopedEvidenceAssertions.Report report, EvidenceAuthority.Query query) =>
        report.Observations.Where(row => IsTarget(row, query))
            .SelectMany(row => row.Original.Lineage.Prepend(row.Original.EvidenceReference))
            .Where(IsToken);

    private static bool IsTarget(ScopedEvidenceAssertions.Observation row, EvidenceAuthority.Query query) =>
        row.Original.CloudResourceId == query.CloudResourceId
        && ClaimMatches(row.Canonical?.Claim ?? row.Original.Claim, query.Claim);

    private static bool Covers(EvidenceAuthority.EvidenceReceipt row, DateTimeOffset at) =>
        row.ApplicableFrom <= at && at < row.ApplicableUntil;

    private static bool ClaimMatches(EvidenceAuthority.Claim? left, EvidenceAuthority.Claim right) =>
        left is not null && left.Provider == right.Provider && left.State == right.State && left.Plane == right.Plane
        && string.Equals(left.ResourceType, right.ResourceType, StringComparison.OrdinalIgnoreCase)
        && string.Equals(left.Property, right.Property, StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, string?> VersionsFor(IReadOnlyList<VersionedAssertion> submitted, EvidenceAuthority.Query query) =>
        submitted.Where(row => row?.Assertion is { } assertion && assertion.Binding == query.AuthorizedBinding
                && assertion.CloudResourceId == query.CloudResourceId && IsToken(assertion.EvidenceReference))
            .GroupBy(row => row.Assertion.EvidenceReference, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group =>
            {
                var distinct = group.Select(row => row.Version).Distinct(StringComparer.Ordinal).Take(2).ToArray();
                return distinct.Length == 1 && IsToken(distinct[0]) ? distinct[0] : null;
            }, StringComparer.Ordinal);

    private static IEnumerable<VersionStamp> StampVersions(IEnumerable<EvidenceAuthority.EvidenceReceipt> receipts,
        Dictionary<string, string?> versions) =>
        receipts.Select(row => new VersionStamp(row.EvidenceReference, ReadVersion(row, versions),
            row.ObservedAt, row.ApplicableFrom, row.ApplicableUntil));

    private static string? ReadVersion(EvidenceAuthority.EvidenceReceipt row, Dictionary<string, string?> versions) =>
        versions.GetValueOrDefault(row.EvidenceReference);

    private static VerifiedChange? ValidChange(Request request, Dictionary<string, string?> versions,
        IReadOnlyList<EvidenceAuthority.EvidenceReceipt> receipts)
    {
        var query = request.Authority;
        var change = request.Change;

        if (change is not { Verified: true } || change.Binding != query.AuthorizedBinding
            || change.ResourceId != query.CloudResourceId || !ClaimMatches(change.Claim, query.Claim)
            || change.ChangedAt == default || change.ChangedAt > query.AsOf
            || !IsToken(change.Before) || !IsToken(change.After) || change.Before == change.After
            || !IsToken(change.EvidenceReference) || !receipts.Any(row => ReadVersion(row, versions) == change.Before)
            || !receipts.Any(row => ReadVersion(row, versions) == change.After))
            return null;

        return change;
    }

    private static bool IsRecordedTransition(VerifiedChange change, IReadOnlyList<EvidenceAuthority.EvidenceReceipt> receipts,
        Dictionary<string, string?> versions) =>
        receipts.All(row => ReadVersion(row, versions) == change.Before && row.ApplicableUntil <= change.ChangedAt
            || ReadVersion(row, versions) == change.After && row.ApplicableFrom >= change.ChangedAt)
        && receipts.Where(row => ReadVersion(row, versions) == change.Before).Select(row => row.Value).Distinct().Count() == 1
        && receipts.Where(row => ReadVersion(row, versions) == change.After).Select(row => row.Value).Distinct().Count() == 1
        && receipts.Any(before => ReadVersion(before, versions) == change.Before
            && receipts.Any(after => ReadVersion(after, versions) == change.After && before.Value != after.Value));

    private static bool IsAzureAccountAccess(EvidenceAuthority.Claim claim) =>
        claim.Provider == CloudProvider.Azure && claim.State == EvidenceAuthority.AssertionState.Observed
        && claim.Plane == EvidenceAuthority.EvidencePlane.ControlPlane
        && string.Equals(claim.ResourceType, "Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase)
        && string.Equals(claim.Property, DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess, StringComparison.OrdinalIgnoreCase);

    private static bool IsToken(string? value) =>
        value is { Length: > 0 and <= 512 } && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);
}
