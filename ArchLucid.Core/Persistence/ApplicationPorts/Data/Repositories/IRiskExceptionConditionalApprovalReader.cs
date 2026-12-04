using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Data.Repositories;

public enum ConditionalApprovalHistoryStatus
{
    NotFound,
    LegacyWithoutConditionalBasis,
    Unverified,
    Recorded,
}

/// <summary>Only Recorded exposes stored approval facts. It never establishes current applicability.</summary>
public sealed record ConditionalApprovalHistoryRead(
    ConditionalApprovalHistoryStatus Status, RiskExceptionConditionalApprovalBasis? Basis = null);

public interface IRiskExceptionConditionalApprovalReader
{
    Task<ConditionalApprovalHistoryRead> ReadLatestAsync(ProjectScopeKey scope, Guid riskExceptionId,
        string findingId, CancellationToken cancellationToken = default);
}
