namespace ArchLucid.Application.Runs.Orchestration;

/// <summary>A canceled or superseded manual delivery must not publish or enter failure retry.</summary>
public sealed class AuthorityManualRetryStoppedException()
    : InvalidOperationException("The Authority retry is no longer active for this delivery.");
