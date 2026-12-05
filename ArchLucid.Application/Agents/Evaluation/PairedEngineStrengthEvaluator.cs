using ArchLucid.Contracts.Agents.Evaluation;

namespace ArchLucid.Application.Agents.Evaluation;

/// <summary>Paired baseline vs candidate scoring without buyer-facing Elo (TB-2408).</summary>
public static class PairedEngineStrengthEvaluator
{
    public static PairedEngineStrengthReport Evaluate(
        string cohortVersion,
        int minimumCasesRequired,
        IReadOnlyList<PairedEngineStrengthCaseResult> cases)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cohortVersion);
        ArgumentNullException.ThrowIfNull(cases);

        if (minimumCasesRequired <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumCasesRequired));
        }

        List<PairedEngineStrengthCaseResult> materialized =
            cases.Where(c => c is not null).OrderBy(c => c.ScenarioId, StringComparer.Ordinal).ToList();

        int wins = materialized.Count(c => c.Outcome == PairedEngineStrengthOutcome.Win);
        int losses = materialized.Count(c => c.Outcome == PairedEngineStrengthOutcome.Loss);
        int draws = materialized.Count(c => c.Outcome == PairedEngineStrengthOutcome.Draw);
        int scored = wins + losses + draws;
        int inconclusive = materialized.Count - scored;

        bool enoughCases = scored >= minimumCasesRequired;
        bool missingEngineIdentity = materialized.Any(c =>
            string.IsNullOrWhiteSpace(c.CandidateEngineIdentity) || string.IsNullOrWhiteSpace(c.BaselineEngineIdentity));
        bool sameEngineJudge = materialized.Any(c =>
            string.Equals(c.CandidateEngineIdentity?.Trim(), c.BaselineEngineIdentity?.Trim(), StringComparison.Ordinal));

        string status;

        if (!enoughCases)
        {
            status = $"Inconclusive: fewer than {minimumCasesRequired} scored cases.";
        }
        else if (missingEngineIdentity)
        {
            status = "Inconclusive: both engine identities are required for every case.";
        }
        else if (sameEngineJudge)
        {
            status = "Inconclusive: at least one case used a same-engine judge (not independent evidence).";
        }
        else if (inconclusive > materialized.Count / 2)
        {
            status = "Inconclusive: majority of cases lacked deterministic scoring.";
        }
        else if (wins > losses)
        {
            status = "Candidate ahead on win/loss count; not an Elo rating.";
        }
        else if (losses > wins)
        {
            status = "Baseline ahead on win/loss count; not an Elo rating.";
        }
        else
        {
            status = "Draw on win/loss count; not an Elo rating.";
        }

        bool stronger = enoughCases && !missingEngineIdentity && !sameEngineJudge && wins > losses && inconclusive <= materialized.Count / 2;

        return new PairedEngineStrengthReport
        {
            CohortVersion = cohortVersion.Trim(),
            MinimumCasesRequired = minimumCasesRequired,
            CaseCount = materialized.Count,
            CandidateStrongerThanBaseline = stronger,
            ConfidenceOrInconclusiveStatus = status,
            Cases = materialized,
        };
    }
}