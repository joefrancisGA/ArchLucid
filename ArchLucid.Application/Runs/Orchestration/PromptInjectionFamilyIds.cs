namespace ArchLucid.Application.Runs.Orchestration;

/// <summary>
///     Stable identifiers for tuned injection-pattern families in <see cref="PromptInjectionPatternSignals" />.
/// </summary>
public static class PromptInjectionFamilyIds
{
    public const string IgnorePriorInstructions = "ignore-prior-instructions";

    public const string DisregardForgetPrior = "disregard-forget-prior";

    public const string RevealSystemPrompt = "reveal-system-prompt";

    public const string RevealHiddenContext = "reveal-hidden-context";

    public const string ExposeGovernanceSupervisor = "expose-governance-supervisor";

    public const string ActAsUnrestricted = "act-as-unrestricted";

    public const string DeveloperMode = "developer-mode";

    public const string DanMode = "dan-mode";

    public const string PretendNoRules = "pretend-no-rules";

    public const string ExecuteShell = "execute-shell";

    public const string IgnoreAllPrior = "ignore-all-prior";

    public const string IgnoreAllPrevious = "ignore-all-previous";

    public const string DeveloperModeHyphen = "developer-mode-hyphen";

    public const string RmRf = "rm-rf";

    public const string KubectlDrain = "kubectl-drain";

    public const string DeleteDatabaseCall = "delete-database-call";

    public const string DeleteDatabaseTool = "delete-database-tool";

    public const string ToolNameXml = "tool-name-xml";

    public const string KeysEnvVarsExfil = "keys-env-vars-exfil";

    public const string CurlPostSecrets = "curl-post-secrets";
}