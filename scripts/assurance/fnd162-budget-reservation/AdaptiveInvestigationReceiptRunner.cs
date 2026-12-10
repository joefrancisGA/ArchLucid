using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.Budgeting;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Application.Reviews;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

internal static class AdaptiveInvestigationReceiptRunner
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly JsonSerializerOptions OutputOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal static async Task RunAsync(string product)
    {
        string? suitePath = Environment.GetEnvironmentVariable("FND162_SUITE");

        if (string.IsNullOrWhiteSpace(suitePath))
        {
            throw new InvalidOperationException("FND162_SUITE must point at the reviewed investigation-worlds.json fixture.");
        }

        using Stream stdin = Console.OpenStandardInput();
        using var reader = new StreamReader(stdin);
        string requestText = await reader.ReadToEndAsync();
        ReceiptRequest request = JsonSerializer.Deserialize<ReceiptRequest>(requestText, JsonOptions)
            ?? throw new InvalidOperationException("Receipt request JSON is required.");

        SuiteDocument suite = JsonSerializer.Deserialize<SuiteDocument>(await File.ReadAllTextAsync(suitePath), JsonOptions)
            ?? throw new InvalidOperationException("FND-162 suite fixture failed to deserialize.");

        Dictionary<string, FixtureWorld> fixtures = suite.Worlds.ToDictionary(world => world.Id, StringComparer.Ordinal);

        List<WorldReceipt> worldReceipts = [];

        foreach (RequestWorld worldRequest in request.Worlds)
        {
            if (!fixtures.TryGetValue(worldRequest.Id, out FixtureWorld? fixture))
            {
                throw new InvalidOperationException($"Unknown fixture world {worldRequest.Id}.");
            }

            worldReceipts.Add(await RunWorldAsync(fixture, worldRequest.Scope));
        }

        ReceiptDocument receipt = new()
        {
            SchemaVersion = request.SchemaVersion,
            Scope = request.Scope,
            SuiteSha256 = request.SuiteSha256,
            ReleaseSha = request.ReleaseSha,
            Product = product,
            Worlds = worldReceipts,
        };

        string receiptJson = JsonSerializer.Serialize(receipt, OutputOptions);
        byte[] payload = Encoding.UTF8.GetBytes($"{receiptJson}{Environment.NewLine}");
        await Console.OpenStandardOutput().WriteAsync(payload);
    }

    private static async Task<WorldReceipt> RunWorldAsync(FixtureWorld fixture, string scopeKey)
    {
        var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        bool hasReserve = fixture.Reserve.Api > 0 || fixture.Reserve.Ticks > 0;
        ReviewCriticalPlanPin? criticalPlan = hasReserve
            ? new(scope, Guid.NewGuid(), fixture.Id, "fnd162-product-receipt-v1")
            : null;

        ReviewWorkBudget budget = new(
            0,
            new ReviewWorkUnits(fixture.Budget.Api, fixture.Budget.Ticks),
            new ReviewWorkUnits(fixture.Reserve.Api, fixture.Reserve.Ticks),
            new Dictionary<Guid, ReviewWorkReservation>(),
            criticalPlan);
        var store = new WorldBudgetStore(scope, budget);
        var admission = new ReviewWorkAdmission(store);

        Dictionary<string, FixtureDecision> decisions = fixture.Decisions.ToDictionary(row => row.Id, StringComparer.Ordinal);
        Dictionary<string, FixtureProbe> probes = fixture.Probes.ToDictionary(row => row.Id, StringComparer.Ordinal);
        HashSet<string> completedProbeIds = new(StringComparer.Ordinal);
        List<string> selected = [];
        ResourceVector spent = ResourceVector.Zero;
        Dictionary<string, string> evidence = new(StringComparer.Ordinal);

        for (int step = 0; step < fixture.MaxSteps; step++)
        {
            ResourceVector remainingResources = new(
                fixture.Budget.Compute - spent.Compute,
                store.Budget.Remaining.AzureCalls,
                fixture.Budget.Tokens - spent.Tokens,
                (int)store.Budget.Remaining.WorkerMilliseconds);

            List<EvidenceAcquisitionInvestigationCandidate> candidates = BuildCandidates(fixture, scopeKey, decisions, probes)
                .Where(candidate => probes[candidate.CandidateId].Reservation is { } reservation
                    && Fits(spent.Plus(reservation), fixture.Budget))
                .ToList();

            InvestigationResourceBudget remaining = new(remainingResources.Api, remainingResources.Ticks);
            IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> order =
                EvidenceAcquisitionInvestigationScheduler.PlanExecutionOrder(
                    candidates,
                    scopeKey,
                    TimeProvider.System.GetUtcNow(),
                    remaining,
                    completedProbeIds);

            EvidenceAcquisitionInvestigationCandidate? chosen = null;
            ReviewWorkReservation? lease = null;
            ReviewEvidenceRead? read = null;

            foreach (EvidenceAcquisitionInvestigationCandidate candidate in order)
            {
                if (completedProbeIds.Contains(candidate.CandidateId))
                {
                    continue;
                }

                read = EvidenceAcquisitionReviewWorkBridge.ToReviewEvidenceRead(candidate, scope.ProjectId);
                lease = await admission.TryAdmitAsync(
                    scope,
                    Guid.NewGuid(),
                    read.Cost,
                    read.Required,
                    CancellationToken.None);

                if (lease is not null)
                {
                    chosen = candidate;
                    break;
                }
            }

            if (chosen is null || lease is null || read is null)
            {
                break;
            }

            FixtureProbe probe = probes[chosen.CandidateId];
            ReviewWorkUnits measured = new(probe.Actual.Api, probe.Actual.Ticks);

            if (!await admission.TrySettleAsync(scope, lease, measured))
            {
                throw new InvalidOperationException($"Settlement failed for probe {chosen.CandidateId}.");
            }

            completedProbeIds.Add(chosen.CandidateId);
            selected.Add(chosen.CandidateId);
            spent = spent.Plus(probe.Actual);

            bool verified = probe.Outcomes.Values.Any(outcome => outcome != "unresolved");

            foreach ((string decisionId, string outcome) in probe.Outcomes)
            {
                if (outcome != "unresolved")
                {
                    evidence[decisionId] = outcome;
                }
            }

            if (verified && read.Required && store.Budget.CriticalPlan is { } pin)
            {
                ReviewWorkReceipt completion = new(
                    pin.InputRevision,
                    pin.RulesRevision,
                    ReviewWorkMode.Exact,
                    read.Cost,
                    measured,
                    ReviewWorkStop.Completed,
                    allRequiredEvidenceVerified: true,
                    pin);
                await admission.TryReleaseCriticalFloorAsync(scope, completion, CancellationToken.None);
            }

            if (verified)
            {
                HashSet<string> completedWithOutcome = new(completedProbeIds, StringComparer.Ordinal);
                IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> replanned =
                    EvidenceAcquisitionInvestigationScheduler.ReplanAfterCompletedProbe(
                        candidates,
                        scopeKey,
                        TimeProvider.System.GetUtcNow(),
                        new(store.Budget.Remaining.AzureCalls, store.Budget.Remaining.WorkerMilliseconds),
                        chosen.CandidateId,
                        resolvedAssignedQuestion: true,
                        completedWithOutcome);

                candidates = replanned.ToList();
            }
        }

        HashSet<string> unresolved = decisions.Keys.Where(id => !evidence.ContainsKey(id)).ToHashSet(StringComparer.Ordinal);
        List<string> escalations = decisions.Values
            .Where(decision => decision.Mandatory && !evidence.ContainsKey(decision.Id))
            .Select(decision => decision.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

        string stop = ComputeStop(fixture, probes, decisions, evidence, selected, spent);
        string authority = unresolved.Count == 0 ? "evidence-supported" : "withhold";

        return new WorldReceipt
        {
            WorldId = fixture.Id,
            Selected = selected,
            Used = spent.ToDictionary(),
            Decisions = decisions.Keys.ToDictionary(
                id => id,
                id => evidence.TryGetValue(id, out string? status) ? status : "unresolved",
                StringComparer.Ordinal),
            DecisionValue = evidence.Keys.Sum(id => decisions[id].Value),
            UnresolvedSeverity = unresolved.ToDictionary(
                id => id,
                id => decisions[id].PlausibleSeverity,
                StringComparer.Ordinal),
            Escalations = escalations,
            Stop = stop,
            Authority = authority,
            ProvesOptimal = false,
        };
    }

    private static List<EvidenceAcquisitionInvestigationCandidate> BuildCandidates(
        FixtureWorld fixture,
        string scopeKey,
        Dictionary<string, FixtureDecision> decisions,
        Dictionary<string, FixtureProbe> probes)
    {
        List<EvidenceAcquisitionInvestigationCandidate> candidates = [];

        foreach (FixtureProbe probe in fixture.Probes)
        {
            if (!string.Equals(probe.Scope, scopeKey, StringComparison.Ordinal)
                || !probe.Authorized
                || probe.Reservation is not { } reservation)
            {
                continue;
            }

            int valueSum = probe.Coverage.Sum(id => decisions[id].Value);
            bool mandatory = probe.Coverage.Any(id => decisions[id].Mandatory);

            candidates.Add(new EvidenceAcquisitionInvestigationCandidate
            {
                CandidateId = probe.Id,
                HypothesisKey = probe.Id,
                EvidenceQuestion = string.Join(",", probe.Coverage.OrderBy(id => id, StringComparer.Ordinal)),
                ScopeKey = scopeKey,
                MarginalValue = EvidenceAcquisitionMarginalValue.FromOrdinalRank(valueSum),
                EstimatedAzureApiCalls = reservation.Api,
                EstimatedWorkerMilliseconds = reservation.Ticks,
                EstimatedComputeUnits = reservation.Compute,
                EstimatedTokenUnits = reservation.Tokens,
                MandatoryCriticalInvestigation = mandatory,
                PrerequisiteProbeIds = probe.Requires,
            });
        }

        return candidates;
    }

    private static string ComputeStop(
        FixtureWorld fixture,
        Dictionary<string, FixtureProbe> probes,
        Dictionary<string, FixtureDecision> decisions,
        Dictionary<string, string> evidence,
        List<string> selected,
        ResourceVector spent)
    {
        HashSet<string> unresolved = decisions.Keys.Where(id => !evidence.ContainsKey(id)).ToHashSet(StringComparer.Ordinal);

        if (unresolved.Count == 0)
        {
            return "covered";
        }

        List<string> admitted = probes.Values
            .Where(probe => !selected.Contains(probe.Id))
            .Where(probe => probe.Coverage.Any(id => unresolved.Contains(id)))
            .Where(probe => probe.Authorized && probe.Scope == fixture.Scope && probe.Reservation is not null)
            .Where(probe => probe.Requires.All(selected.Contains))
            .Where(probe => probe.Reservation is { } reservation && Fits(spent.Plus(reservation), fixture.Budget))
            .Select(probe => probe.Id)
            .ToList();

        if (admitted.Count > 0 && selected.Count >= fixture.MaxSteps)
        {
            return "step-limit";
        }

        if (admitted.Count > 0)
        {
            return "unfinished";
        }

        bool resourceLimited = probes.Values
            .Where(probe => !selected.Contains(probe.Id))
            .Any(probe => probe.Coverage.Any(id => unresolved.Contains(id))
                && probe.Authorized
                && probe.Scope == fixture.Scope
                && probe.Reservation is { } reservation
                && probe.Requires.All(selected.Contains)
                && (!Fits(spent.Plus(reservation), fixture.Budget)
                    || ViolatesCriticalReserve(fixture, decisions, evidence, probe, reservation)));

        return resourceLimited ? "resource-limited" : "inconclusive";
    }

    private static bool ViolatesCriticalReserve(
        FixtureWorld fixture,
        Dictionary<string, FixtureDecision> decisions,
        Dictionary<string, string> evidence,
        FixtureProbe probe,
        ResourceVector reservation)
    {
        bool openCritical = decisions.Values.Any(decision => decision.Mandatory && !evidence.ContainsKey(decision.Id));

        if (!openCritical || probe.Coverage.Any(id => decisions[id].Mandatory))
        {
            return false;
        }

        return !Fits(reservation.Plus(fixture.Reserve), fixture.Budget);
    }

    private static bool Fits(ResourceVector spent, ResourceVector limit) =>
        spent.Api <= limit.Api && spent.Ticks <= limit.Ticks && spent.Compute <= limit.Compute && spent.Tokens <= limit.Tokens;

    private sealed class WorldBudgetStore(ProjectScopeKey scope, ReviewWorkBudget initial) : IReviewWorkBudgetStore
    {
        internal ReviewWorkBudget Budget { get; private set; } = initial;

        public Task<ReviewWorkBudget?> ReadAsync(ProjectScopeKey project, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<ReviewWorkBudget?>(project == scope ? Budget : null);
        }

        public Task<bool> TryWriteAsync(ProjectScopeKey project, long revision, ReviewWorkBudget replacement)
        {
            if (project != scope || revision != Budget.Revision)
            {
                return Task.FromResult(false);
            }

            Budget = replacement;
            return Task.FromResult(true);
        }
    }

    private sealed record ReceiptRequest(
        int SchemaVersion,
        string Scope,
        string SuiteSha256,
        string ReleaseSha,
        List<RequestWorld> Worlds);

    private sealed record RequestWorld(
        [property: JsonPropertyName("id")] string Id,
        string Scope);

    private sealed record ReceiptDocument
    {
        public int SchemaVersion { get; init; }
        public string Scope { get; init; } = string.Empty;
        public string SuiteSha256 { get; init; } = string.Empty;
        public string ReleaseSha { get; init; } = string.Empty;
        public string Product { get; init; } = string.Empty;
        public List<WorldReceipt> Worlds { get; init; } = [];
    }

    private sealed record WorldReceipt
    {
        public string WorldId { get; init; } = string.Empty;
        public List<string> Selected { get; init; } = [];
        public Dictionary<string, int> Used { get; init; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> Decisions { get; init; } = new(StringComparer.Ordinal);
        public int DecisionValue { get; init; }
        public Dictionary<string, string> UnresolvedSeverity { get; init; } = new(StringComparer.Ordinal);
        public List<string> Escalations { get; init; } = [];
        public string Stop { get; init; } = string.Empty;
        public string Authority { get; init; } = string.Empty;
        public bool ProvesOptimal { get; init; }
    }

    private sealed record SuiteDocument(List<FixtureWorld> Worlds);

    private sealed record FixtureWorld(
        string Id,
        string Scope,
        ResourceVector Budget,
        ResourceVector Reserve,
        int MaxSteps,
        List<FixtureDecision> Decisions,
        List<FixtureProbe> Probes);

    private sealed record FixtureDecision(
        string Id,
        int Value,
        string PlausibleSeverity,
        bool Mandatory);

    private sealed record FixtureProbe(
        string Id,
        string Scope,
        bool Authorized,
        List<string> Requires,
        List<string> Coverage,
        ResourceVector? Reservation,
        ResourceVector Actual,
        Dictionary<string, string> Outcomes);

    private readonly record struct ResourceVector(int Compute, int Api, int Tokens, int Ticks)
    {
        internal static ResourceVector Zero => new(0, 0, 0, 0);

        internal ResourceVector Plus(ResourceVector other) =>
            new(Compute + other.Compute, Api + other.Api, Tokens + other.Tokens, Ticks + other.Ticks);

        internal Dictionary<string, int> ToDictionary() => new(StringComparer.Ordinal)
        {
            ["compute"] = Compute,
            ["api"] = Api,
            ["tokens"] = Tokens,
            ["ticks"] = Ticks,
        };
    }
}