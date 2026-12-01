using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Runs;

/// <summary>
///     Captures Working Career vs Rehearsal door onto the run header at first execute start (CG-019).
///     Structural execution mode already lives on the run; this stamp freezes the Working door.
/// </summary>
public interface IExecuteTimeCareerPostureCaptureService
{
    Task TryCaptureAndPersistAsync(string runId, CancellationToken cancellationToken = default);

    /// <summary>Stamps an unsealed header in the current scope. The caller persists it in its existing unit of work.</summary>
    Task<bool> TryCaptureOnHeaderAsync(RunRecord header, CancellationToken cancellationToken = default);
}
