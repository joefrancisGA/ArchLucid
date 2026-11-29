using System.Text.RegularExpressions;

using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Findings;

public interface IFindingMergeConflictResolutionService
{
    Task<FindingMergeConflictResolveResult> TryResolveAsync(
        ScopeContext scope,
        Guid runId,
        string conflictFindingId,
        FindingMergeConflictResolutionAction action,
        CancellationToken cancellationToken = default);
}

public sealed partial class FindingMergeConflictResolutionService(
    IRunRepository runRepository,
    IFindingsSnapshotRepository findingsSnapshotRepository) : IFindingMergeConflictResolutionService
{
    private const string ConflictFindingType = FindingMergeReviewEvidence.ConflictType;
    private const string ResolvedConflictFindingType = "FindingMergeConflictResolved";
    private const string ConflictEngineType = FindingMergeReviewEvidence.ConflictEngine;
    private const string ResolutionActionPropertyKey = "findingMerge.resolutionAction";
    private static readonly Regex MemberFindingIdsRegex = MemberFindingIdsPattern();

    public async Task<FindingMergeConflictResolveResult> TryResolveAsync(
        ScopeContext scope,
        Guid runId,
        string conflictFindingId,
        FindingMergeConflictResolutionAction action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(conflictFindingId);

        if (!Enum.IsDefined(action))
            throw new ArgumentOutOfRangeException(nameof(action));

        RunRecord? run = await runRepository.GetByIdAsync(scope, runId, cancellationToken).ConfigureAwait(false);

        if (run?.FindingsSnapshotId is not Guid snapshotId)
            return FindingMergeConflictResolveResult.NotFound;

        FindingsSnapshot? snapshot = await findingsSnapshotRepository
            .GetByIdAsync(scope, snapshotId, cancellationToken)
            .ConfigureAwait(false);

        if (snapshot?.Findings is not { Count: > 0 } findings)
            return FindingMergeConflictResolveResult.NotFound;

        Finding? existingConflictRow = findings
            .FirstOrDefault(finding =>
                string.Equals(finding.FindingId, conflictFindingId, StringComparison.OrdinalIgnoreCase));

        if (existingConflictRow is null)
            return FindingMergeConflictResolveResult.NotFound;

        if (string.Equals(existingConflictRow.FindingType, ResolvedConflictFindingType, StringComparison.Ordinal))
        {
            if (existingConflictRow.Properties.TryGetValue(ResolutionActionPropertyKey, out string? resolution) &&
                resolution != action.ToString())
                throw new ConflictException("This finding merge conflict was already resolved with a different action.");

            return FindingMergeConflictResolveResult.AlreadyResolved;
        }

        if (!string.Equals(existingConflictRow.FindingType, ConflictFindingType, StringComparison.Ordinal))
            return FindingMergeConflictResolveResult.NotFound;

        Finding conflictFinding = existingConflictRow;

        List<string> memberFindingIds = ExtractMemberFindingIds(conflictFinding.Rationale);

        if (memberFindingIds.Count == 0)
            return FindingMergeConflictResolveResult.NotFound;

        List<Finding> members = findings
            .Where(finding => memberFindingIds.Contains(finding.FindingId ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            .ToList();

        bool allAvailable = members.Select(item => item.FindingId).ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals(memberFindingIds);
        conflictFinding.Properties.TryGetValue(FindingMergeReviewEvidence.PrimaryIdPropertyKey, out string? primaryId);
        Finding? primary = primaryId is not null
            ? members.SingleOrDefault(member => member.FindingId == primaryId)
            : allAvailable ? members.OrderBy(member => member.EngineType, StringComparer.Ordinal)
                .ThenBy(member => member.FindingId, StringComparer.Ordinal).FirstOrDefault() : null;

        if (primary is null || (!allAvailable && action != FindingMergeConflictResolutionAction.AcceptPrimary))
            throw new ConflictException("The original finding candidates needed for this resolution are unavailable.");

        Finding? alternate = members.Count == 2 ? members.SingleOrDefault(member => member != primary) : null;
        if (action == FindingMergeConflictResolutionAction.AcceptAlternate && alternate is null)
            throw new ConflictException("Accept alternate requires exactly one original alternate finding.");

        Finding? keep = action switch
        {
            FindingMergeConflictResolutionAction.AcceptPrimary => primary,
            FindingMergeConflictResolutionAction.AcceptAlternate => alternate,
            _ => null,
        };
        HashSet<string> idsToRemove = keep is null ? [] : members.Where(member => member != keep)
            .Select(member => member.FindingId).ToHashSet(StringComparer.Ordinal);

        List<Finding> updatedFindings = findings
            .Where(finding => !idsToRemove.Contains(finding.FindingId ?? string.Empty))
            .ToList();

        Finding? resolvedConflict = updatedFindings
            .FirstOrDefault(finding =>
                string.Equals(finding.FindingId, conflictFinding.FindingId, StringComparison.OrdinalIgnoreCase));

        if (resolvedConflict is null)
            return FindingMergeConflictResolveResult.NotFound;

        resolvedConflict.FindingType = ResolvedConflictFindingType;
        resolvedConflict.Properties ??= new Dictionary<string, string>(StringComparer.Ordinal);
        resolvedConflict.Properties[ResolutionActionPropertyKey] = action.ToString();

        snapshot.Findings = updatedFindings;

        snapshot.EngineFailures = snapshot.EngineFailures
            .Where(failure => failure.EngineType != ConflictEngineType || failure.Category != conflictFinding.Category ||
                !memberFindingIds.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(ExtractMemberFindingIds(failure.ErrorMessage)))
            .ToList();

        await findingsSnapshotRepository.SaveAsync(snapshot, cancellationToken).ConfigureAwait(false);

        return FindingMergeConflictResolveResult.Resolved;
    }

    private static List<string> ExtractMemberFindingIds(string? rationale)
    {
        Match match = MemberFindingIdsRegex.Match(rationale ?? string.Empty);

        if (!match.Success)
            return [];

        return match.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static id => id.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    [GeneratedRegex(@"FindingIds=\[(.*?)\]", RegexOptions.CultureInvariant)]
    private static partial Regex MemberFindingIdsPattern();
}
