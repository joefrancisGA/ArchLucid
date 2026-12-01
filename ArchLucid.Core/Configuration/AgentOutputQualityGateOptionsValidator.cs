using Microsoft.Extensions.Options;

namespace ArchLucid.Core.Configuration;

/// <summary>
///     Ensures <see cref="AgentOutputQualityGateOptions" /> is coherent when options validation runs at host startup.
/// </summary>
public sealed class AgentOutputQualityGateOptionsValidator : IValidateOptions<AgentOutputQualityGateOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, AgentOutputQualityGateOptions options)
    {
        if (options is null) throw new ArgumentNullException(nameof(options));

        if (options.Mode == AgentOutputQualityGateMode.PilotStrict
            && !(options.PilotStrictMinAgentResultFaithfulnessSupportRatio is >= 0d and <= 1d))
        {
            return ValidateOptionsResult.Fail(
                $"{AgentOutputQualityGateOptions.SectionPath}: {nameof(AgentOutputQualityGateOptions.Mode)} "
                + $"{nameof(AgentOutputQualityGateMode.PilotStrict)} requires "
                + $"{nameof(AgentOutputQualityGateOptions.PilotStrictMinAgentResultFaithfulnessSupportRatio)} "
                + "to be a finite ratio in [0, 1] (mandatory floor for AgentResult→evidence grounding).");
        }

        if (options.Mode == AgentOutputQualityGateMode.PilotStrict
            && !(options.PilotStrictMinFaithfulnessSupportRatio is > 0d and <= 1d))
        {
            return ValidateOptionsResult.Fail(
                $"{AgentOutputQualityGateOptions.SectionPath}: {nameof(AgentOutputQualityGateOptions.Mode)} "
                + $"{nameof(AgentOutputQualityGateMode.PilotStrict)} requires "
                + $"{nameof(AgentOutputQualityGateOptions.PilotStrictMinFaithfulnessSupportRatio)} "
                + "to be a finite ratio in (0, 1] (aggregate explanation faithfulness floor).");
        }

        if (options is { Mode: AgentOutputQualityGateMode.PilotStrict, PilotStrictMinEvidenceRefCount: <= 0 })
        {
            return ValidateOptionsResult.Fail(
                $"{AgentOutputQualityGateOptions.SectionPath}: {nameof(AgentOutputQualityGateOptions.Mode)} "
                + $"{nameof(AgentOutputQualityGateMode.PilotStrict)} requires "
                + $"{nameof(AgentOutputQualityGateOptions.PilotStrictMinEvidenceRefCount)} > 0.");
        }

        if (options.MaxAutoRetries < 0)
        {
            return ValidateOptionsResult.Fail(
                $"{AgentOutputQualityGateOptions.SectionPath}: {nameof(AgentOutputQualityGateOptions.MaxAutoRetries)} must be >= 0.");
        }

        return ValidateOptionsResult.Success;
    }
}
