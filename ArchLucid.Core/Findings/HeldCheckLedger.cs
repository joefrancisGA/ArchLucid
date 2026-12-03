using System.Collections.Concurrent;

using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Analysis;

namespace ArchLucid.Core.Findings;

/// <summary>In-memory held-check collector threaded through <see cref="Contracts.Architecture.FindingAnalysisContext" />.</summary>
public sealed class HeldCheckLedger : IHeldCheckLedger
{
    private readonly ConcurrentDictionary<(string EngineType, HeldCheckInputCode InputCode), byte> _records = new();

    private int _resourceCoverageGap;
    private CoverageRecord? _resourceCoverage;

    public ResourceAnalysisCoverageDetail? ResourceCoverage => Volatile.Read(ref _resourceCoverage)?.Coverage;
    public RecordedResourceContradictions? ResourceContradictions => Volatile.Read(ref _resourceCoverage)?.Contradictions;

    public void RecordResourceCoverage(ResourceAnalysisCoverageDetail coverage) =>
        RecordResourceCoverage(coverage, null);

    public void RecordResourceCoverage(ResourceAnalysisCoverageDetail coverage, RecordedResourceContradictions? contradictions) =>
        Interlocked.CompareExchange(ref _resourceCoverage,
            new(coverage, contradictions?.EvidenceArtifactId == coverage.EvidenceArtifactId ? contradictions : null), null);

    private sealed record CoverageRecord(ResourceAnalysisCoverageDetail Coverage, RecordedResourceContradictions? Contradictions);

    public void RecordResourceCoverageGap() => Interlocked.Exchange(ref _resourceCoverageGap, 1);

    public bool HasResourceCoverageGap => Volatile.Read(ref _resourceCoverageGap) != 0;

    public void Record(string engineType, HeldCheckInputCode inputCode)
    {
        if (string.IsNullOrWhiteSpace(engineType))
        {
            return;
        }

        _records[(engineType.Trim(), inputCode)] = 0;
    }

    public IReadOnlyList<HeldCheckLedgerRollupEntry> BuildRollup()
    {
        KeyValuePair<(string EngineType, HeldCheckInputCode InputCode), byte>[] snapshot = _records.ToArray();

        if (snapshot.Length == 0)
        {
            return [];
        }

        Dictionary<HeldCheckInputCode, HashSet<string>> enginesByCode = new();

        foreach (KeyValuePair<(string EngineType, HeldCheckInputCode InputCode), byte> pair in snapshot)
        {
            if (!enginesByCode.TryGetValue(pair.Key.InputCode, out HashSet<string>? engineTypes))
            {
                engineTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                enginesByCode[pair.Key.InputCode] = engineTypes;
            }

            engineTypes.Add(pair.Key.EngineType);
        }

        return enginesByCode
            .Select(static pair => new HeldCheckLedgerRollupEntry
            {
                InputCode = pair.Key,
                EngineCount = pair.Value.Count,
                EngineTypes = pair.Value
                    .OrderBy(static engineType => engineType, StringComparer.OrdinalIgnoreCase)
                    .ToList(),
            })
            .OrderByDescending(static entry => entry.EngineCount)
            .ThenBy(static entry => entry.InputCode)
            .ToList();
    }

    /// <summary>No-ops when the analysis context or ledger is absent (golden harness).</summary>
    public static void TryRecord(
        Contracts.Architecture.FindingAnalysisContext? analysisContext,
        string engineType,
        HeldCheckInputCode inputCode)
    {
        analysisContext?.HeldCheckLedger?.Record(engineType, inputCode);
    }
}
