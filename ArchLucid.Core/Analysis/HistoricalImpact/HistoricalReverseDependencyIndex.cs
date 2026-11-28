using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Core.Analysis.HistoricalImpact;

/// <summary>Indexes retained component and dependency witnesses for an exact authorized project.</summary>
public sealed class HistoricalReverseDependencyIndex
{
    private readonly ProjectScopeKey _scope;
    private readonly Dictionary<string, Entry> _records;
    private readonly Dictionary<(ComponentKind Kind, string Id), List<(string RecordId, ComponentPin Pin)>> _byComponent = [];
    private readonly Dictionary<string, List<(string Consumer, bool Verified)>> _consumers = new(StringComparer.Ordinal);
    private readonly HashSet<string> _unknown = new(StringComparer.Ordinal);
    private readonly HashSet<string> _unclosedGraph = new(StringComparer.Ordinal);

    public HistoricalReverseDependencyIndex(ProjectScopeKey scope, IEnumerable<Entry> entries)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(entries);

        _scope = scope;
        _records = new(StringComparer.Ordinal);

        foreach (var entry in entries.OrderBy(entry => entry.RecordId, StringComparer.Ordinal))
        {
            if (entry.Scope != scope)
                throw new ArgumentException("A historical lineage entry does not belong to the authorized project.", nameof(entries));

            if (!Identity(entry.RecordId) || !Enum.IsDefined(entry.Kind) ||
                !_records.TryAdd(entry.RecordId, entry with
                {
                    Components = entry.Components.ToArray(), Inputs = entry.Inputs.ToArray(), CompleteFor = entry.CompleteFor?.ToArray()
                }))
                throw new ArgumentException("Historical lineage record identities and kinds must be unambiguous.", nameof(entries));
        }

        BuildIndexes();
    }

    public bool HasIncompleteLineage => _unknown.Count != 0 || _records.Values.Any(record => !record.Complete);

    public IReadOnlyList<Impact> Assess(ProjectScopeKey scope, Defect defect, CancellationToken cancellationToken = default)
    {
        if (scope != _scope)
            throw new ArgumentException("The impact index cannot be queried outside its authorized project.", nameof(scope));

        ArgumentNullException.ThrowIfNull(defect);
        HashSet<string> versions = new(defect.Versions, StringComparer.Ordinal);
        HashSet<string> digests = new(defect.Sha256Digests, StringComparer.OrdinalIgnoreCase);

        if (!Identity(defect.ComponentId) || !Enum.IsDefined(defect.Kind) || (versions.Count == 0 && digests.Count == 0)
            || versions.Any(version => !Identity(version)) || digests.Any(digest => !Digest(digest)))
            throw new ArgumentException("Supply an exact, valid affected version or SHA-256 digest.", nameof(defect));

        Dictionary<string, (ImpactState State, string Witness)> states = new(StringComparer.Ordinal);
        Queue<string> frontier = new();

        ComponentIdentity target = new(defect.Kind, defect.ComponentId);
        foreach (var record in _records.Values.OrderBy(record => record.RecordId, StringComparer.Ordinal))
        {
            if (_unknown.Contains(record.RecordId) || (!record.Complete && record.CompleteFor?.Contains(target) != true))
                Update(record.RecordId, ImpactState.UnknownLineage, record.RecordId);
        }

        if (_byComponent.TryGetValue((defect.Kind, defect.ComponentId), out var matches))
        {
            foreach (var (recordId, pin) in matches)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var state = Match(pin, versions, digests);
                Update(recordId, state, recordId);
            }
        }

        while (frontier.TryDequeue(out string? current))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (state, witness) = states[current];

            if (!_consumers.TryGetValue(current, out var consumers))
                continue;

            foreach (var (consumer, verified) in consumers)
            {
                var downstream = state == ImpactState.ConfirmedExposure && (!verified || _unclosedGraph.Contains(current))
                    ? ImpactState.PotentiallyAffected : state;
                Update(consumer, downstream, witness);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return _records.Values.OrderBy(record => record.RecordId, StringComparer.Ordinal)
            .Select(record => states.TryGetValue(record.RecordId, out var impact)
            ? new Impact(record.RecordId, record.Kind, impact.State, impact.Witness)
            : new Impact(record.RecordId, record.Kind, ImpactState.DemonstrablyUnaffected, null)).ToArray();

        void Update(string id, ImpactState state, string witness)
        {
            if (state == ImpactState.DemonstrablyUnaffected ||
                (states.TryGetValue(id, out var previous) && previous.State >= state))
                return;

            states[id] = (state, witness);
            frontier.Enqueue(id);
        }
    }

    private void BuildIndexes()
    {
        Dictionary<string, int> remainingInputs = _records.Keys.ToDictionary(id => id, _ => 0, StringComparer.Ordinal);

        foreach (var entry in _records.Values)
        {
            foreach (var pin in entry.Components)
            {
                if (!pin.Verified || !Identity(pin.ComponentId) || !Enum.IsDefined(pin.Kind) ||
                    (!Identity(pin.Version) && !Digest(pin.Sha256)))
                    _unknown.Add(entry.RecordId);

                if (!Identity(pin.ComponentId) || !Enum.IsDefined(pin.Kind))
                    continue;

                var key = (pin.Kind, pin.ComponentId);

                if (!_byComponent.TryGetValue(key, out var indexed))
                    _byComponent.Add(key, indexed = []);

                indexed.Add((entry.RecordId, pin));
            }

            foreach (var input in entry.Inputs.GroupBy(link => link.RecordId, StringComparer.Ordinal))
            {
                string inputId = input.Key;

                if (!Identity(inputId) || !_records.ContainsKey(inputId))
                {
                    _unknown.Add(entry.RecordId);
                    continue;
                }

                bool verified = input.All(link => link.Verified);

                if (!verified)
                    _unknown.Add(entry.RecordId);

                if (!_consumers.TryGetValue(inputId, out var consumers))
                    _consumers.Add(inputId, consumers = []);

                consumers.Add((entry.RecordId, verified));
                remainingInputs[entry.RecordId]++;
            }
        }

        // A cyclic purported provenance graph cannot establish non-exposure. Mark the cycle and its dependents.
        Queue<string> ready = new(remainingInputs.Where(pair => pair.Value == 0).Select(pair => pair.Key));

        while (ready.TryDequeue(out string? id))
        {
            if (!_consumers.TryGetValue(id, out var consumers))
                continue;

            foreach (var (consumer, _) in consumers)
            {
                if (--remainingInputs[consumer] == 0)
                    ready.Enqueue(consumer);
            }
        }

        _unclosedGraph.UnionWith(remainingInputs.Where(pair => pair.Value > 0).Select(pair => pair.Key));
        _unknown.UnionWith(_unclosedGraph);
    }

    private static ImpactState Match(ComponentPin pin, HashSet<string> versions, HashSet<string> digests)
    {
        bool hasVersion = Identity(pin.Version);
        bool hasDigest = Digest(pin.Sha256);

        // Only verified evidence can rule out a candidate. Declared but unverified pins do not certify exclusion.

        if (pin.Verified &&
            ((versions.Count > 0 && hasVersion && !versions.Contains(pin.Version!)) ||
             (digests.Count > 0 && hasDigest && !digests.Contains(pin.Sha256!))))
            return ImpactState.DemonstrablyUnaffected;

        return pin.Verified && (versions.Count == 0 || hasVersion) && (digests.Count == 0 || hasDigest)
            ? ImpactState.ConfirmedExposure : ImpactState.PotentiallyAffected;
    }

    private static bool Identity(string? value) => !string.IsNullOrWhiteSpace(value) && value == value.Trim();

    private static bool Digest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
}
