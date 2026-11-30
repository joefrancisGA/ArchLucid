namespace ArchLucid.Cli.Commands;

/// <summary>Argument parsing for <see cref="DraftNewCommand" />.</summary>
internal static class DraftNewCommandArgParser
{
    public static DraftNewCommandOptions? Parse(string[] args, out string? error)
    {
        error = null;
        string? intentText = null;
        string? systemName = null;
        string? businessOutcome = null;
        string apiBaseUrl = string.Empty;
        bool apiBaseUrlFromArgument = false;
        bool skipMustQuestions = false;
        bool noAutoExecute = false;

        for (int index = 0; index < args.Length; index++)
        {
            string current = args[index];

            if (string.Equals(current, "--text", StringComparison.OrdinalIgnoreCase))
            {
                if (!HasOptionValue(args, index))
                {
                    error = "Missing value for --text.";

                    return null;
                }

                intentText = args[++index];

                continue;
            }

            if (string.Equals(current, "--system-name", StringComparison.OrdinalIgnoreCase))
            {
                if (!HasOptionValue(args, index))
                {
                    error = "Missing value for --system-name.";

                    return null;
                }

                systemName = args[++index];

                continue;
            }

            if (string.Equals(current, "--business-outcome", StringComparison.OrdinalIgnoreCase))
            {
                if (!HasOptionValue(args, index))
                {
                    error = "Missing value for --business-outcome.";

                    return null;
                }

                businessOutcome = args[++index];

                continue;
            }

            if (string.Equals(current, "--api-base-url", StringComparison.OrdinalIgnoreCase))
            {
                if (!HasOptionValue(args, index))
                {
                    error = "Missing value for --api-base-url.";

                    return null;
                }

                apiBaseUrl = args[++index].Trim().TrimEnd('/');
                apiBaseUrlFromArgument = true;

                continue;
            }

            if (string.Equals(current, "--skip-must-questions", StringComparison.OrdinalIgnoreCase))
            {
                skipMustQuestions = true;

                continue;
            }

            if (string.Equals(current, "--no-auto-execute", StringComparison.OrdinalIgnoreCase))
            {
                noAutoExecute = true;

                continue;
            }

            error = $"Unknown argument for 'draft new': {current}.";

            return null;
        }

        return new DraftNewCommandOptions
        {
            IntentText = intentText,
            SystemName = systemName,
            BusinessOutcome = businessOutcome,
            ApiBaseUrl = apiBaseUrl,
            ApiBaseUrlFromArgument = apiBaseUrlFromArgument,
            SkipMustQuestions = skipMustQuestions,
            NoAutoExecute = noAutoExecute,
        };
    }

    private static bool HasOptionValue(string[] args, int optionIndex)
    {
        if (optionIndex + 1 >= args.Length)
            return false;

        string next = args[optionIndex + 1];
        if (string.IsNullOrWhiteSpace(next))
            return false;

        // Descriptive text may start with dashes. A single long-option token is not a value.
        return !next.StartsWith("--", StringComparison.Ordinal) || next.Any(char.IsWhiteSpace);
    }
}
