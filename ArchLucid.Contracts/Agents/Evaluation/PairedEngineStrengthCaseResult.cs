namespace ArchLucid.Contracts.Agents.Evaluation;

public sealed class PairedEngineStrengthCaseResult
{
    public required string ScenarioId
    {
        get;
        init;
    }

    public required string AnalysisFamily
    {
        get;
        init;
    }

    public PairedEngineStrengthOutcome Outcome
    {
        get;
        init;
    }

    public string ScoringBasis
    {
        get;
        init;
    } = string.Empty;

    public required string CandidateEngineIdentity
    {
        get;
        init;
    }

    public required string BaselineEngineIdentity
    {
        get;
        init;
    }
}