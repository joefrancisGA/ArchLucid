using System.Text.Json;

using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.OperationalErrors;
using ArchLucid.Persistence.Connections;

using ArchLucid.Core.Text;

namespace ArchLucid.Application.OperationalErrors;

public static class OperationalErrorRecordBuilder
{
    public static OperationalErrorRecord Build(OperationalErrorCaptureRequest request, OperationalErrorOptions options)
    {
        if (options.MaxMessageLength < 1)
            throw new ArgumentOutOfRangeException(nameof(options), "MaxMessageLength must be at least 1.");

        Exception? exception = request.Exception;
        bool hasSqlError = SqlExceptionErrorMetadata.TryRead(exception, out SqlExceptionErrorMetadata sqlError);

        string message = request.MessageOverride ?? exception?.Message ?? "HTTP error";

        return new OperationalErrorRecord
        {
            Id = Guid.NewGuid(),
            OccurredUtc = TimeProvider.System.UtcNowDateTime(),
            Source = request.Source,
            Category = ResolveCategory(request.Category, hasSqlError),
            HttpStatusCode = request.HttpStatusCode,
            HttpMethod = TruncateNullable(LogSanitizer.Sanitize(request.HttpMethod), 16),
            RequestPath = TruncateNullable(LogSanitizer.Sanitize(request.RequestPath), 2048),
            ProblemType = TruncateNullable(LogSanitizer.Sanitize(request.ProblemType), 256),
            ExceptionType = TruncateNullable(LogSanitizer.Sanitize(exception?.GetType().FullName), 512),
            Message = TruncateRequired(LogSanitizer.Sanitize(message), options.MaxMessageLength),
            StackTrace = TruncateNullable(LogSanitizer.Sanitize(exception?.StackTrace), options.MaxStackTraceLength),
            SqlErrorNumber = hasSqlError ? sqlError.Number : null,
            SqlErrorState = hasSqlError ? sqlError.State : null,
            CorrelationId = TruncateNullable(LogSanitizer.Sanitize(request.CorrelationId), 128),
            OtelTraceId = TruncateNullable(LogSanitizer.Sanitize(request.OtelTraceId), 64),
            TenantId = request.TenantId,
            WorkspaceId = request.WorkspaceId,
            ProjectId = request.ProjectId,
            ActorUserId = TruncateNullable(LogSanitizer.Sanitize(request.ActorUserId), 256),
            DetailJson = BuildDetailJson(request, exception)
        };
    }

    private static string ResolveCategory(string requestedCategory, bool hasSqlError)
    {
        if (hasSqlError)
            return OperationalErrorCategory.DatabaseError;

        return requestedCategory;
    }

    private static string BuildDetailJson(OperationalErrorCaptureRequest request, Exception? exception)
    {
        Dictionary<string, string> detail = new(StringComparer.Ordinal);

        if (request.DetailFields is not null)

            foreach (KeyValuePair<string, string> pair in request.DetailFields)
                detail[pair.Key] = LogSanitizer.Sanitize(pair.Value) ?? string.Empty;

        List<string> innerSummaries = SummarizeInnerExceptions(exception);

        if (innerSummaries.Count > 0)
            detail["innerExceptions"] = string.Join(" | ", innerSummaries);

        return JsonSerializer.Serialize(detail);
    }

    private static List<string> SummarizeInnerExceptions(Exception? exception)
    {
        List<string> summaries = new();

        for (Exception? current = exception?.InnerException; current is not null; current = current.InnerException)
        {
            summaries.Add($"{current.GetType().Name}: {LogSanitizer.Sanitize(current.Message)}");

            if (summaries.Count >= 5)
                break;
        }

        return summaries;
    }

    private static string? TruncateNullable(string? value, int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        if (string.IsNullOrEmpty(value))
            return null;

        return UnicodeTextBoundary.ScalarPrefix(value, maxLength);
    }

    private static string TruncateRequired(string value, int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        if (string.IsNullOrEmpty(value))
            return string.Empty;

        return UnicodeTextBoundary.ScalarPrefix(value, maxLength);
    }
}
