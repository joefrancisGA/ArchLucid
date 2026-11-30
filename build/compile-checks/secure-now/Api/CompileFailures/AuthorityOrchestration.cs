using System;

namespace SecureNow.Api.CompileFailures;

internal static class AuthorityOrchestration
{
    internal static Type RunExecutor =>
        typeof(global::ArchLucid.Application.Runs.Orchestration.IArchitectureRunExecuteOrchestrator);
}
