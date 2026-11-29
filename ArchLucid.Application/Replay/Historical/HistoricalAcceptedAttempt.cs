namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalAcceptedAttempt(string Id, string? PromptTemplate, string? PromptTemplateVersion, string? Provider,
    string? ModelDeployment, string? ParametersSha256, HistoricalAttemptDisposition ValidationDisposition)
{
    public string? ModelVersion { get; init; }
    public string? PromptContentSha256 { get; init; }
    public int? RecordedAttemptIndex { get; init; }
}
