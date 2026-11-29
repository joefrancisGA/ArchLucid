using System.Globalization;

using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Persistence.Findings;

/// <summary>
/// Maps TB-382 insight-density fields between <see cref="Finding" /> and <c>dbo.FindingRecords</c> TINYINT columns.
/// </summary>
internal static class FindingInsightDensityColumnCodec
{
    internal static byte? ToTreatmentStorage(FindingTreatment? value)
    {
        if (value is null)
        {
            return null;
        }

        return (byte)value.Value;
    }

    internal static FindingTreatment? FromTreatmentStorage(byte? value)
    {
        if (value is null)
        {
            return null;
        }

        return DefinedEnum.TryParse(value.Value.ToString(CultureInfo.InvariantCulture), ignoreCase: false, out FindingTreatment parsed)
            ? parsed
            : null;
    }

    internal static byte? ToClassificationStorage(FindingClassification? value)
    {
        if (value is null)
        {
            return null;
        }

        return (byte)value.Value;
    }

    internal static FindingClassification? FromClassificationStorage(byte? value)
    {
        if (value is null)
        {
            return null;
        }

        return DefinedEnum.TryParse(value.Value.ToString(CultureInfo.InvariantCulture), ignoreCase: false, out FindingClassification parsed)
            ? parsed
            : null;
    }
}
