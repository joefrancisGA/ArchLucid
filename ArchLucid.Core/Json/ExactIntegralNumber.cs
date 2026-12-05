using System.Globalization;

namespace ArchLucid.Core.Json;

/// <summary>Reads compatibility numeric values without rounding a fraction or changing integer identity.</summary>
internal static class ExactIntegralNumber
{
    internal static bool TryParseInt32(string? raw, out int value)
    {
        if (TryParseInt64(raw, out long numeric) && numeric is >= int.MinValue and <= int.MaxValue)
        {
            value = (int)numeric;
            return true;
        }

        value = default;
        return false;
    }

    internal static bool TryParseInt64(string? raw, out long value)
    {
        if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return true;

        if (!string.IsNullOrWhiteSpace(raw))
        {
            string trimmed = raw.Trim();

            if (decimal.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal parsed)
                && parsed is >= long.MinValue and <= long.MaxValue
                && HasIntegralDecimalDigits(trimmed))
            {
                value = (long)parsed;
                return true;
            }
        }

        value = default;
        return false;
    }

    // Floating-point conversion can round a fractional decimal (or an underflow)
    // to an integer. Check the original decimal digits before accepting the result.
    internal static bool HasIntegralDecimalDigits(string raw)
    {
        ReadOnlySpan<char> text = raw.AsSpan();
        int exponentIndex = text.IndexOfAny('e', 'E');
        ReadOnlySpan<char> mantissa = exponentIndex < 0 ? text : text[..exponentIndex];

        int fractionalDigits = 0;
        int trailingZeros = 0;
        bool afterDecimalPoint = false;
        bool hasNonzeroDigit = false;

        foreach (char digit in mantissa)
        {
            if (digit == '.')
            {
                afterDecimalPoint = true;
                continue;
            }

            if (digit is '+' or '-')
                continue;

            if (digit is < '0' or > '9')
                return false;

            if (afterDecimalPoint)
                fractionalDigits++;

            if (digit == '0')
            {
                trailingZeros++;
            }
            else
            {
                hasNonzeroDigit = true;
                trailingZeros = 0;
            }
        }

        if (!hasNonzeroDigit)
            return true;

        int exponent = 0;
        if (exponentIndex >= 0
            && !int.TryParse(text[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out exponent))
        {
            return false;
        }

        return (long)fractionalDigits - trailingZeros <= exponent;
    }
}
