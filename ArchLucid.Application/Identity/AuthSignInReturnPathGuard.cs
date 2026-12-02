namespace ArchLucid.Application.Identity;

/// <summary>Prevents open redirects while preserving in-app return paths.</summary>
public static class AuthSignInReturnPathGuard
{
    private const int MaxPercentDecodePasses = 8;

    public static string? TryNormalize(string? returnPath)
    {
        if (string.IsNullOrWhiteSpace(returnPath))
        {
            return null;
        }

        string candidate = returnPath.Trim();

        if (ContainsControlCharacter(candidate))
        {
            return null;
        }

        string? normalized = TryNormalizeRelativePath(candidate);

        if (normalized is null)
            return null;

        return TryNormalizeAfterPercentDecoding(candidate, normalized);
    }

    private static string? TryNormalizeRelativePath(string candidate)
    {
        if (!candidate.StartsWith("/", StringComparison.Ordinal)
            || ContainsProtocolRelativeTraversal(candidate)
            || ContainsSlashHomoglyph(candidate)
            || ContainsDotHomoglyph(candidate)
            || ContainsDotDotSegment(candidate)
            || candidate.Contains('\\', StringComparison.Ordinal)
            || ContainsAtSignInPath(candidate)
            || candidate.Contains("://", StringComparison.Ordinal))
        {
            return null;
        }

        return candidate;
    }

    private static bool ContainsProtocolRelativeTraversal(string path)
    {
        return path.StartsWith("//", StringComparison.Ordinal)
            || path.StartsWith("/\\", StringComparison.Ordinal)
            || path.Contains("//", StringComparison.Ordinal)
            || path.Contains("/\\", StringComparison.Ordinal);
    }

    private static string? TryNormalizeAfterPercentDecoding(string candidate, string normalized)
    {
        string working = candidate;

        for (int decodePass = 0; decodePass < MaxPercentDecodePasses && working.Contains('%', StringComparison.Ordinal); decodePass++)
        {
            string decoded;

            try
            {
                decoded = Uri.UnescapeDataString(working);
            }
            catch (UriFormatException)
            {
                return null;
            }

            if (string.Equals(decoded, working, StringComparison.Ordinal))
                break;

            if (ContainsControlCharacter(decoded))
                return null;

            string? decodedNormalized = TryNormalizeRelativePath(decoded);

            if (decodedNormalized is null)
                return null;

            working = decoded;
            normalized = decodedNormalized;
        }

        if (ContainsResidualEncodedTraversal(working))
            return null;

        return normalized;
    }

    private static bool ContainsResidualEncodedTraversal(string candidate)
    {
        string working = candidate;

        for (int decodePass = 0; decodePass < MaxPercentDecodePasses && working.Contains('%', StringComparison.Ordinal); decodePass++)
        {
            if (ContainsPercentEncodedPathSeparator(working))
                return true;

            string decoded;

            try
            {
                decoded = Uri.UnescapeDataString(working);
            }
            catch (UriFormatException)
            {
                return true;
            }

            if (string.Equals(decoded, working, StringComparison.Ordinal))
                break;

            if (ContainsProtocolRelativeTraversal(decoded)
                || ContainsSlashHomoglyph(decoded)
                || ContainsDotHomoglyph(decoded)
                || ContainsDotDotSegment(decoded)
                || decoded.Contains('\\', StringComparison.Ordinal)
                || ContainsAtSignInPath(decoded)
                || decoded.Contains("://", StringComparison.Ordinal))
            {
                return true;
            }

            working = decoded;
        }

        return ContainsPercentEncodedPathSeparator(working)
            || ContainsTrailingPercentAfterDecodeCap(working);
    }

    private static bool ContainsTrailingPercentAfterDecodeCap(string candidate) =>
        candidate.Contains('%', StringComparison.Ordinal);

    private static bool ContainsPercentEncodedPathSeparator(string candidate)
    {
        string lower = candidate.ToLowerInvariant();

        return lower.Contains("%2f", StringComparison.Ordinal)
            || lower.Contains("%5c", StringComparison.Ordinal)
            || lower.Contains("%2e", StringComparison.Ordinal);
    }

    private static bool ContainsControlCharacter(string candidate)
    {
        foreach (char ch in candidate)
        {
            if (char.IsControl(ch))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsSlashHomoglyph(string candidate)
    {
        foreach (char ch in candidate)
        {
            if (IsSlashHomoglyph(ch))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsDotHomoglyph(string candidate)
    {
        foreach (char ch in candidate)
        {
            if (IsDotHomoglyph(ch))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsDotDotSegment(string candidate)
    {
        ReadOnlySpan<char> pathOnly = GetPathWithoutQueryOrFragment(candidate);

        if (pathOnly.Contains("../".AsSpan(), StringComparison.Ordinal))
            return true;

        foreach (Range segmentRange in pathOnly.Split('/'))
        {
            if (pathOnly[segmentRange].SequenceEqual("..".AsSpan()))
            {
                return true;
            }
        }

        return false;
    }
    private static bool ContainsAtSignInPath(string candidate)
    {
        ReadOnlySpan<char> pathOnly = GetPathWithoutQueryOrFragment(candidate);

        foreach (char ch in pathOnly)
        {
            if (IsAtSignHomoglyph(ch))
            {
                return true;
            }
        }

        return false;
    }

    // Browsers may normalize these to "@" and treat the path as userinfo-shaped open redirects.
    private static bool IsAtSignHomoglyph(char ch) =>
        ch == '@'
        || ch == '\uFF20' // ＠ FULLWIDTH COMMERCIAL AT
        || ch == '\uFE6B'; // ﹫ SMALL COMMERCIAL AT

    private static ReadOnlySpan<char> GetPathWithoutQueryOrFragment(string candidate)
    {
        int endIndex = candidate.Length;
        int queryIndex = candidate.IndexOf('?', StringComparison.Ordinal);

        if (queryIndex >= 0)
        {
            endIndex = queryIndex;
        }

        int fragmentIndex = candidate.IndexOf('#', StringComparison.Ordinal);

        if (fragmentIndex >= 0 && fragmentIndex < endIndex)
        {
            endIndex = fragmentIndex;
        }

        return candidate.AsSpan(0, endIndex);
    }

    // Browsers may normalize these to "/" or "\\" and treat the path as protocol-relative.
    private static bool IsSlashHomoglyph(char ch) =>
        ch == '\uFF0F' // ／ FULLWIDTH SOLIDUS
        || ch == '\uFF3C' // ＼ FULLWIDTH REVERSE SOLIDUS
        || ch == '\u2215' // ∕ DIVISION SLASH
        || ch == '\u2216' // ∖ SET MINUS
        || ch == '\u2044' // ⁄ FRACTION SLASH
        || ch == '\uFE68' // ﹨ SMALL REVERSE SOLIDUS
        || ch == '\u2571' // ╱ BOX DRAWINGS LIGHT DIAGONAL UPPER RIGHT TO LOWER LEFT
        || ch == '\u29F6' // ⧶ SOLIDUS WITH OVERLAY
        || ch == '\u29F7' // ⧷ REVERSE SOLIDUS WITH TICK
        || ch == '\u29F8' // ⧸ BIG SOLIDUS
        || ch == '\u29FA' // ⧺ DOUBLE SOLIDUS OPERATOR (distinct from ⫽ U+2AFD)
        || ch == '\u2AFD' // ⫽ DOUBLE SOLIDUS OPERATOR
        || ch == '\u2572' // ╲ BOX DRAWINGS LIGHT DIAGONAL UPPER LEFT TO LOWER RIGHT
        || ch == '\u29F9' // ⧹ BIG REVERSE SOLIDUS
        || ch == '\u29F5' // ⧵ REVERSE SOLIDUS OPERATOR
        || ch == '\u29B8' // ⦸ CIRCLED REVERSE SOLIDUS
        || ch == '\u29C4' // ⧄ SQUARED RISING DIAGONAL SLASH
        || ch == '\u29C5' // ⧅ SQUARED FALLING DIAGONAL SLASH
        || ch == '\u2AFB' // ⫻ TRIPLE SOLIDUS BINARY RELATION
        || ch == '\u2298' // ⊘ CIRCLED DIVISION SLASH
        || ch == '\u2E4A' // ⹊ DOTTED SOLIDUS
        || ch == '\u244A' // ⑊ OCR DOUBLE BACKSLASH
        || ch == '\u27C8' // ⟈ REVERSE SOLIDUS PRECEDING SUBSET
        || ch == '\u27C9' // ⟉ SUPERSET PRECEDING SOLIDUS
        || ch == '\u27CB' // ⟋ MATHEMATICAL RISING DIAGONAL
        || ch == '\u27CD' // ⟍ MATHEMATICAL FALLING DIAGONAL
        || ch == '\u29F4' // ⧴ SOLIDUS INTEROPERATOR
        || ch == '\u2AFF'; // ⫿ DOUBLE REVERSE SOLIDUS OPERATOR

    // Browsers may normalize these to "." and treat homoglyph ".." segments like parent traversal.
    private static bool IsDotHomoglyph(char ch) =>
        ch == '\uFF0E' // ． FULLWIDTH FULL STOP
        || ch == '\uFE52' // ﹒ SMALL FULL STOP
        || ch == '\u00B7' // · MIDDLE DOT
        || ch == '\u2024' // ․ ONE DOT LEADER
        || ch == '\u2025' // ‥ TWO DOT LEADER
        || ch == '\u3002' // 。 IDEOGRAPHIC FULL STOP
        || ch == '\u06D4' // ۔ ARABIC FULL STOP
        || ch == '\u0387' // · GREEK ANO TELEIA
        || ch == '\u2027' // ‧ HYPHENATION POINT
        || ch == '\u22C5' // ⋅ DOT OPERATOR
        || ch == '\u2219' // ∙ BULLET OPERATOR
        || ch == '\u1362' // ። ETHIOPIC FULL STOP
        || ch == '\u05C3' // ׃ HEBREW PUNCTUATION SOF PASUQ
        || ch == '\u2E31' // ⸱ WORD SEPARATOR MIDDLE DOT
        || ch == '\u2E33' // ⸳ RAISED DOT
        || ch == '\u2981' // ⦁ Z NOTATION SPOT
        || ch == '\u16EB' // ᛫ RUNIC SINGLE PUNCTUATION
        || ch == '\u1427' // ᐧ CANADIAN SYLLABICS FINAL MIDDLE DOT
        || ch == '\u1803' // ᠃ MONGOLIAN FULL STOP
        || ch == '\u166E' // ᙮ CANADIAN SYLLABICS FULL STOP
        || ch == '\u2E30' // ⸰ RING POINT
        || ch == '\uA78F' // ꞏ LATIN LETTER SINOLOGICAL DOT
        || ch == '\u0701' // ܁ SYRIAC SUPRALINEAR FULL STOP
        || ch == '\u0702' // ܂ SYRIAC SUBLINEAR FULL STOP
        || ch == '\uFF61' // ｡ HALFWIDTH IDEOGRAPHIC FULL STOP
        || ch == '\uFE12' // ︒ PRESENTATION FORM FOR VERTICAL IDEOGRAPHIC FULL STOP
        || ch == '\uFE30' // ︰ PRESENTATION FORM FOR VERTICAL TWO DOT LEADER
        || ch == '\u30FB' // ・ KATAKANA MIDDLE DOT
        || ch == '\uFF65'; // ･ HALFWIDTH KATAKANA MIDDLE DOT
}
