using System.Globalization;

namespace ArchLucid.Contracts.User;

/// <summary>Stored values for personal ROI loaded hourly cost (USD).</summary>
public static class RoiLoadedHourlyCostUsdValues
{
    public const decimal Default = 150m;

    public const decimal Min = 1m;

    public const decimal Max = 10_000m;

    public static decimal ParseOrDefault(string? value) => TryParseStored(value, out decimal parsed) ? parsed : Default;

    public static string Serialize(decimal value)
    {
        decimal normalized = value < Min ? Min : value > Max ? Max : decimal.Round(value, 2, MidpointRounding.AwayFromZero);

        return normalized.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static bool IsExplicitValue(string? value) => TryParseStored(value, out _);

    private static bool TryParseStored(string? value, out decimal parsed)
    {
        // Stored values use a decimal point and no digit grouping (see Serialize).
        const NumberStyles styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

        return decimal.TryParse(value?.Trim(), styles, CultureInfo.InvariantCulture, out parsed)
            && parsed >= Min
            && parsed <= Max;
    }
}
