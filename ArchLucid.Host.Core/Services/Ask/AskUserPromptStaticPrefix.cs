namespace ArchLucid.Host.Core.Services.Ask;

/// <summary>Stable Ask user-message prefix for Azure prompt-cache alignment (TB-681).</summary>
internal static class AskUserPromptStaticPrefix
{
    internal const string ArchitectUserPrefix =
        "Answer using ONLY the sections below (structured context, retrieved evidence, conversation history, user question). " +
        "Do not invent services, findings, artifacts, or costs not present in the supplied materials.\n\n";

    /// <summary>Stable draft-intake user-message prefix (PP-03 / TB-681 peer).</summary>
    internal const string IntakeUserPrefix =
        "Use ONLY the draft context JSON, conversation history, and latest message sections below.\n\n";
}
