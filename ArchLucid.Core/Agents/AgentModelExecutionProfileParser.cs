namespace ArchLucid.Core.Agents;

using ArchLucid.Core.Json;

/// <summary>Parses API and tenant-setting profile labels (TB-870).</summary>
public static class AgentModelExecutionProfileParser
{
    public static bool TryParse(string? value, out AgentModelExecutionProfile profile)
    {
        profile = AgentModelExecutionProfile.Balanced;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string normalized = value.Trim();

        if (global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(normalized, ignoreCase: true, out AgentModelExecutionProfile parsed))
        {
            profile = parsed;

            return true;
        }

        if (ExactIntegralNumber.TryParseInt32(normalized, out int ordinal)
            && global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(ordinal.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out AgentModelExecutionProfile ordinalValue))
        {
            profile = ordinalValue;

            return true;
        }

        if (string.Equals(normalized, "high-assurance", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "high assurance", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "high_assurance", StringComparison.OrdinalIgnoreCase))
        {
            profile = AgentModelExecutionProfile.HighAssurance;

            return true;
        }

        return false;
    }


    public static string Format(AgentModelExecutionProfile profile)
    {
        return profile switch
        {
            AgentModelExecutionProfile.Economy => nameof(AgentModelExecutionProfile.Economy),
            AgentModelExecutionProfile.HighAssurance => nameof(AgentModelExecutionProfile.HighAssurance),
            _ => nameof(AgentModelExecutionProfile.Balanced)
        };
    }
}
