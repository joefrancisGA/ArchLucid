using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Assurance.Fnd129;

/// <summary>Synthetic intended-path witnesses at the SecureNow ledger read boundary.</summary>
internal sealed class SecureNowCountProjection : IPostureObservationLedger, IScopeContextProvider
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Key(1), Key(2), Key(3));
    private static readonly Guid Subscription = Key(4);
    private static readonly Guid Designation = Key(5);
    private static readonly DateTime Epoch = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly string Projection = Convert.ToHexString(SHA256.HashData("fnd129-count-v1"u8));
    private readonly List<Observation> observations = [];

    internal async Task<int> CountAsync(IReadOnlySet<string> present, int day, JsonElement frame, string[][][]? gradualPaths)
    {
        // Unrelated inventory is not path support. Two witnesses for one asset exercise
        // production observation normalization without comparing alert or weighted units.
        Exposure[] rows = present.Contains("edge") && present.Contains("route") && present.Contains("service")
            ? [new(Key(6), [Key(7)]), new(Key(6), [Key(8)])]
            : [];
        int checkpointSpacing = 1;
        if (gradualPaths is not null)
        {
            // Supply every active witness to the normalizer with the same asset key
            // for both of the first asset's paths. Do not deduplicate upstream.
            rows = gradualPaths.SelectMany((paths, asset) => paths
                .Select((facts, path) => (facts, path))
                .Where(entry => entry.facts.All(present.Contains))
                .Select(entry => new Exposure(Key(1000 + asset), [Key(2000 + asset * 2 + entry.path)])))
                .ToArray();
            checkpointSpacing = 30;
        }

        var captured = Freeze(new(Key(100 + day), Subscription, Epoch.AddDays(day), Projection,
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(frame.GetRawText()))), true, rows));
        observations.Add(captured);
        var trend = await new SecureNowPostureTrend(this, this).ReadAsync(
            Subscription, Designation, captured.EffectiveUtc, TimeSpan.FromDays(5 * checkpointSpacing), TimeSpan.FromDays(checkpointSpacing), default);
        if (trend.State != SecureNowPostureTrend.Status.Known || trend.LatestCapture != captured.CaptureId
            || trend.BaselineDesignation != Designation || trend.ExposureCount is not int count)
            throw new InvalidDataException("SecureNow did not observe comparable evidence at the exact checkpoint.");

        return count;
    }

    public ScopeContext GetCurrentScope() => new()
    {
        TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
    };

    public Task<Accepted?> ReadAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId, Guid designationId,
        CancellationToken ct)
    {
        VerifyScope(scope, subscriptionId);
        if (designationId != Designation)
            throw new InvalidDataException("Unexpected synthetic baseline designation.");

        return Task.FromResult<Accepted?>(new(Designation, Epoch, observations[0]));
    }

    public Task<IReadOnlyList<Observation>> ListAsync(ProjectScopeKey scope, Guid subscriptionId, DateTime fromUtc,
        DateTime throughUtc, int limit, CancellationToken ct)
    {
        VerifyScope(scope, subscriptionId);
        return Task.FromResult<IReadOnlyList<Observation>>(observations
            .Where(row => row.EffectiveUtc >= fromUtc && row.EffectiveUtc <= throughUtc)
            .OrderByDescending(row => row.EffectiveUtc).Take(limit).ToArray());
    }

    public Task<WriteResult> AppendAsync(ProjectScopeKey scope, Observation observation, CancellationToken ct) =>
        throw new InvalidOperationException("The synthetic replay ledger is read-only.");

    public Task<WriteResult> AcceptAsync(ProjectScopeKey scope, Guid designationId, Guid captureId,
        Guid subscriptionId, string projectionSha256, CancellationToken ct) =>
        throw new InvalidOperationException("The synthetic replay ledger is read-only.");

    private static void VerifyScope(ProjectScopeKey scope, Guid subscriptionId)
    {
        if (scope != Scope || subscriptionId != Subscription)
            throw new InvalidDataException("Unexpected synthetic ledger scope.");
    }

    private static Guid Key(int value) => new(value, 0, 0, new byte[8]);
}
