using System.Text;

using ArchLucid.Application.Pilots;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Governance;

namespace ArchLucid.Application.Exports;

/// <summary>
///     Mirrors <c>export-transparency-trail-section.ts</c> for sponsor PDF/DOCX career exports (FC-32).
/// </summary>
public static class TransparencyTrailMarkdownFormatter
{
    public const string ExportIncompleteBanner =
        "> **Career export blocked (ADR 0073):** This sealed record does not include a complete transparency trail (asserted, inferred, skipped). Do not treat this artifact as a defensible stamp.";

    public const string AssertionKeyNotStoredLabel = "Assertion key was not stored.";

    public const string AssertionKeyStoredEmptyLabel = "Assertion key was stored empty.";

    public const string AssertionValueNotStoredLabel = "Assertion value was not stored.";

    public const string AssertionValueStoredEmptyLabel = "Assertion value was stored empty.";

    public const string SkippedQuestionKeyNotStoredLabel = "Question key was not stored.";

    public const string SkippedQuestionsNotRecordedCopy =
        "Skipped questions were not recorded on this transparency trail.";

    public const string SkippedQuestionsNotRecordedLabel = SkippedQuestionsNotRecordedCopy;

    public const string QuestionWordingNotStoredOnAnswerSuffix =
        " — Question wording was not stored on this answer.";

    public static bool IsComplete(TransparencyTrail? trail)
    {
        if (trail is null)
        {
            return false;
        }

        return trail.Asserted is not null && trail.Inferred is not null && trail.Skipped is not null;
    }

    public static void AppendMarkdownSection(StringBuilder sb, TransparencyTrail? trail)
    {
        ArgumentNullException.ThrowIfNull(sb);

        if (!IsComplete(trail))
        {
            sb.AppendLine(ExportIncompleteBanner);
            sb.AppendLine();

            return;
        }

        TransparencyTrail completeTrail = trail!;

        (IReadOnlyList<AssertedTrailEntry> asserted, IReadOnlyList<OpenQuestionsWorkingDocumentExportEntry> workingDocumentOpenQuestions) =
            OpenQuestionsExportHonesty.SanitizeAssertedForCareerExport(completeTrail.Asserted);

        sb.AppendLine("## Transparency trail");
        sb.AppendLine();
        sb.AppendLine("What was asserted, inferred, and skipped for this review.");
        sb.AppendLine();
        AppendAssertedSection(sb, asserted);
        AppendInferredSection(sb, completeTrail.Inferred);
        AppendSkippedSections(sb, completeTrail.Skipped);
        OpenQuestionsExportHonesty.AppendWorkingDocumentMarkdownSection(sb, workingDocumentOpenQuestions);
        sb.AppendLine();
    }

    private static void AppendAssertedSection(StringBuilder sb, IReadOnlyList<AssertedTrailEntry> asserted)
    {
        sb.AppendLine($"### Asserted ({asserted.Count})");
        sb.AppendLine();

        if (asserted.Count == 0)
        {
            sb.AppendLine("_None recorded._");
            sb.AppendLine();

            return;
        }

        foreach (AssertedTrailEntry entry in asserted)
        {
            sb.AppendLine($"- {FormatAssertedTrailExportLine(entry)}");
        }

        sb.AppendLine();
    }

    private static void AppendInferredSection(StringBuilder sb, IReadOnlyList<InferredTrailEntry> inferred)
    {
        sb.AppendLine($"### Inferred ({inferred.Count})");
        sb.AppendLine();

        if (inferred.Count == 0)
        {
            sb.AppendLine("_None recorded._");
            sb.AppendLine();

            return;
        }

        foreach (InferredTrailEntry entry in inferred)
        {
            sb.AppendLine($"- {FormatInferredTrailExportLine(entry)}");
        }

        sb.AppendLine();
    }

    private static void AppendSkippedSections(
        StringBuilder sb,
        IReadOnlyList<SkippedQuestionTrailEntry> skipped)
    {
        List<SkippedQuestionTrailEntry> mustSkipped =
            skipped.Where(static entry => entry is { Tier: ElicitationQuestionTier.Must }).ToList();
        List<SkippedQuestionTrailEntry> shouldSkipped =
            skipped.Where(static entry => entry is not null && entry.Tier != ElicitationQuestionTier.Must).ToList();
        bool hasUnrecordedEntries = mustSkipped.Count + shouldSkipped.Count != skipped.Count;

        if (hasUnrecordedEntries)
        {
            sb.AppendLine("_Some skipped-question entries were not recorded. The counts below include recorded entries only._");
            sb.AppendLine();
        }

        if (mustSkipped.Count > 0)
        {
            sb.AppendLine($"### Skipped MUST questions ({mustSkipped.Count})");
            sb.AppendLine();

            foreach (SkippedQuestionTrailEntry entry in mustSkipped)
            {
                sb.AppendLine($"- {FormatSkippedTrailExportLine(entry)}");
            }

            sb.AppendLine();
        }

        if (shouldSkipped.Count > 0)
        {
            sb.AppendLine($"### Skipped SHOULD questions ({shouldSkipped.Count})");
            sb.AppendLine();

            foreach (SkippedQuestionTrailEntry entry in shouldSkipped)
            {
                sb.AppendLine($"- {FormatSkippedTrailExportLine(entry)}");
            }

            sb.AppendLine();
        }

        if (mustSkipped.Count == 0)
        {
            sb.AppendLine("### Skipped MUST questions (0)");
            sb.AppendLine();
            sb.AppendLine(hasUnrecordedEntries
                ? "_No recorded skipped questions were classified as MUST._"
                : "_Skipped MUST questions were stored empty._");
            sb.AppendLine();
        }

        if (shouldSkipped.Count == 0)
        {
            sb.AppendLine("### Skipped SHOULD questions (0)");
            sb.AppendLine();

            if (skipped.Count == 0)
            {
                sb.AppendLine($"_{SkippedQuestionsNotRecordedCopy}_");
            }
            else
            {
                sb.AppendLine(hasUnrecordedEntries
                    ? "_No recorded skipped questions were classified as SHOULD._"
                    : "_Skipped SHOULD questions were stored empty._");
            }

            sb.AppendLine();
        }
    }

    internal static string FormatAssertedTrailLine(AssertedTrailEntry entry)
    {
        string key = entry.Key is null
            ? AssertionKeyNotStoredLabel
            : entry.Key.Trim().Length > 0
                ? FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(entry.Key.Trim())
                : AssertionKeyStoredEmptyLabel;

        return $"{key}: {FormatAssertedTrailValue(entry.Value)}";
    }

    internal static string FormatAssertedTrailExportLine(AssertedTrailEntry entry)
    {
        string line = FormatAssertedTrailLine(entry);
        string responder = FormatAssertedTrailResponderSuffix(entry.ResponderLabel);
        string questionId = FormatAssertedTrailQuestionIdSuffix(entry.QuestionId);
        string recordedUtc = FormatAssertedTrailRecordedUtcSuffix(entry.RecordedUtc);

        return $"{line}{responder}{questionId}{recordedUtc}{FormatAssertedTrailQuestionWordingSuffix(entry)}";
    }

    internal static string FormatAssertedTrailQuestionWordingSuffix(AssertedTrailEntry entry)
    {
        if (!IsAnswerExportAssertedEntry(entry))
        {
            return string.Empty;
        }

        return QuestionWordingNotStoredOnAnswerSuffix;
    }

    private static bool IsAnswerExportAssertedEntry(AssertedTrailEntry entry)
    {
        if (entry.Key.StartsWith("answer.", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(entry.QuestionId);
    }

    internal static string FormatAssertedTrailResponderSuffix(string? responderLabel)
    {
        if (responderLabel is null)
        {
            return " — Responder was not stored.";
        }

        string trimmed = responderLabel.Trim();

        return trimmed.Length > 0
            ? $" — {FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(trimmed)}"
            : " — Responder was stored empty.";
    }

    internal static string FormatAssertedTrailQuestionIdSuffix(string? questionId)
    {
        if (questionId is null)
        {
            return " — Question id was not stored.";
        }

        string trimmed = questionId.Trim();

        return trimmed.Length > 0
            ? $" — Question id: {FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(trimmed)}"
            : " — Question id was stored empty.";
    }

    internal static string FormatAssertedTrailRecordedUtcSuffix(DateTime? recordedUtc)
    {
        if (recordedUtc is null)
        {
            return " — Answer recorded time was not stored.";
        }

        return $" — Answer recorded time: {recordedUtc.Value:O}";
    }

    internal static string FormatAssertedTrailValue(string? value)
    {
        if (value is null)
        {
            return AssertionValueNotStoredLabel;
        }

        return value.Trim().Length > 0
            ? FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(value.Trim())
            : AssertionValueStoredEmptyLabel;
    }

    internal static string FormatInferredTrailExportLine(InferredTrailEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return
            $"{FormatInferredTrailKey(entry)}: {FormatInferredTrailValue(entry)} ({entry.FormatExportConfidenceSegment()})";
    }

    private static string FormatInferredTrailKey(InferredTrailEntry entry)
    {
        if (entry.Key is null)
        {
            return InferredTrailEntry.KeyNotStoredLabel;
        }

        string trimmed = entry.Key.Trim();

        return trimmed.Length > 0
            ? FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(trimmed)
            : InferredTrailEntry.KeyStoredEmptyLabel;
    }

    private static string FormatInferredTrailValue(InferredTrailEntry entry)
    {
        if (entry.Value is null)
        {
            return InferredTrailEntry.ValueNotStoredLabel;
        }

        string trimmed = entry.Value.Trim();

        return trimmed.Length > 0
            ? FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(trimmed)
            : InferredTrailEntry.ValueStoredEmptyLabel;
    }

    internal static string FormatSkippedTrailExportLine(SkippedQuestionTrailEntry entry)
    {
        return $"{FormatSkippedTrailQuestionKey(entry.QuestionKey)} ({entry.Tier})";
    }

    internal static string FormatSkippedTrailQuestionKey(string? questionKey)
    {
        string trimmed = questionKey?.Trim() ?? string.Empty;

        return trimmed.Length > 0
            ? FirstValueReportMarkdownFormatting.WrapMarkdownInlineCode(trimmed)
            : SkippedQuestionKeyNotStoredLabel;
    }
}
