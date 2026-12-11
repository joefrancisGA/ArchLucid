using ArchLucid.Contracts.Metadata;

namespace ArchLucid.Application.Runs;

/// <summary>
///     Buyer-facing execution summary for run detail payloads — aligns with first-value report provenance semantics.
/// </summary>
public static class RunExecutionFlavorSummary
{
    /// <summary>
    ///     Short paragraph explaining agent execution for sponsors. <paramref name="hostAgentExecutionMode" /> reflects
    ///     <c>AgentExecution:Mode</c> on the API host at HTTP request time (not a historical snapshot if configuration
    ///     changes).
    /// </summary>
    public static string Build(ArchitectureRun run, string? hostAgentExecutionMode)
    {
        return run is null ? throw new ArgumentNullException(nameof(run)) : Build(run.RealModeFellBackToSimulator, hostAgentExecutionMode);
    }

    /// <summary>
    ///     Same semantics as <see cref="Build(ArchitectureRun, string?)" /> using persisted fallback flag from any run
    ///     read model (authority or architecture aggregate).
    /// </summary>
    public static string Build(bool realModeFellBackToSimulator, string? hostAgentExecutionMode)
    {
        if (realModeFellBackToSimulator)
        {
            return "Part of this review used a documented deterministic analysis path after the primary path did not complete. Treat numeric highlights conservatively and use sponsor exports for the full provenance table.";
        }

        if (string.IsNullOrWhiteSpace(hostAgentExecutionMode))
        {
            return "Agent execution mode was not stored for this API host when this page was loaded. Treat agent-assisted steps conservatively until you confirm host configuration.";
        }

        string mode = hostAgentExecutionMode.Trim();

        return string.Equals(mode, "Real", StringComparison.OrdinalIgnoreCase)
            ? "Agent-assisted steps used your API host’s configured model path when this page was loaded."
            : "Agent-assisted steps used a deterministic analysis path on this host (no billable model calls for those steps).";
    }
}