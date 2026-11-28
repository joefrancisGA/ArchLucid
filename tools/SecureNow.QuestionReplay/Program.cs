using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.InfraEvidence.SecureNowPolicy;

using ArchLucid.Application.InfraEvidence.SecureNowQuestionDispositions;

if (args.Length > 0 && args[0] == "--azure-policy-baseline")
    return await WriteAzurePolicyBaselineAsync(args);

if (args.Length is not (4 or 5) ||
    args[0] != "--zip" || args[2] != "--out" ||
    (args.Length == 5 && args[4] != "--include-identifiers"))
{
    Console.Error.WriteLine(
        "Usage: dotnet run --project tools/SecureNow.QuestionReplay -- " +
        "--zip <existing-evidence.zip> --out <local-report.json> [--include-identifiers]");
    return 2;
}

string zipPath = Path.GetFullPath(args[1]);
string outPath = Path.GetFullPath(args[3]);
bool includeIdentifiers = args.Length == 5;

try
{
    FileInfo info = new(zipPath);
    if (!info.Exists || info.Length == 0 || info.Length > SecureNowOfflineQuestionReplay.MaximumZipBytes)
        throw new InvalidDataException("Input ZIP is missing, empty or over the offline size limit.");

    byte[] bytes = await File.ReadAllBytesAsync(zipPath);
    SecureNowOfflineQuestionReplayResult replay = SecureNowOfflineQuestionReplay.Replay(bytes);

    var output = new
    {
        schema = "securenow.offline-native-questions.v1",
        status = "PARTIAL_QUESTION_REPLAY",
        limitations = new[]
        {
            "Uses production Azure ZIP reader, security-edge projector and diagram-question compiler.",
            "Does NOT execute SQL-backed path engines, stored inferred connections, policy packs, existing dispositions, or API authorization.",
            "Absence of a resource or edge is NOT a favorable security finding and does not establish access denial.",
            "Generated question count is a subset of the complete SecureNow question queue.",
            "Raw customer ZIP input and output remain tenant-confidential.",
        },
        replay.SubscriptionId,
        replay.PackageSha256,
        replay.CaptureUtc,
        replay.ResourceCount,
        replay.RelationshipCount,
        replay.CompletenessWarningCount,
        replay.DiagramCandidates,
        questionCount = replay.Questions.Count,
        questions = replay.Questions.Select(q => new
        {
            q.QuestionKey,
            source = q.Source.ToString(),
            scope = q.ScopeKind.ToString(),
            q.EvidenceFingerprint,
            resourceId = includeIdentifiers ? q.ResourceId : null,
            resourceSha256 = HashIdentifier(q.ResourceId),
            questionText = includeIdentifiers ? q.QuestionText : null,
            reasonText = includeIdentifiers ? q.ReasonText : null,
            status = "Open",
            answeredByReplay = false,
        }).ToList(),
    };

    Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
    await File.WriteAllTextAsync(outPath,
        JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }) + "\n");
    Console.WriteLine(
        $"Offline native question replay: {replay.ResourceCount} resources, " +
        $"{replay.RelationshipCount} relationships, {replay.Questions.Count} partial questions.");
    return 0;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                           or InvalidDataException or JsonException)
{
    Console.Error.WriteLine($"SecureNow offline native replay failed: {ex.Message}");
    return 2;
}

static async Task<int> WriteAzurePolicyBaselineAsync(string[] args)
{
    if (args.Length is not (5 or 6) || args[1] != "--zip" || args[3] != "--out"
        || (args.Length == 6 && args[5] != "--include-identifiers"))
    {
        Console.Error.WriteLine("Usage: dotnet run --project tools/SecureNow.QuestionReplay -- " +
            "--azure-policy-baseline --zip <existing-evidence.zip> --out <local-report.json> [--include-identifiers]");
        return 2;
    }

    try
    {
        string zipPath = Path.GetFullPath(args[2]);
        string outputPath = Path.GetFullPath(args[4]);
        bool identifiers = args.Length == 6;
        var info = new FileInfo(zipPath);
        if (!info.Exists || info.Length is 0 or > SecureNowOfflineQuestionReplay.MaximumZipBytes)
            throw new InvalidDataException("Input ZIP is missing, empty or over the offline size limit.");

        byte[] bytes = await File.ReadAllBytesAsync(zipPath);
        var report = AzurePolicyBaselineAssessment.Assess(bytes, TimeProvider.System.GetUtcNow());
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        json.Converters.Add(new JsonStringEnumConverter());
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        // Evidence input is immutable and existing output is never overwritten.
        await using var destination = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write);
        await JsonSerializer.SerializeAsync(destination, new
        {
            schema = "securenow.offline-azure-policy-baseline.v1",
            limitations = new[]
            {
                "Read-only assessment of captured evidence, not a live evaluation, certification, or remediation decision.",
                "Unobserved assignments, enrollments, exemptions, and workload dependencies are not evidence of absence.",
                "Dependency observations do not certify workload readiness. Input and output are tenant-confidential.",
            },
            report.PackageSha256,
            report.CapturedAt,
            report.AssessedAt,
            report.PackageEvidenceFresh,
            assessments = report.Assessments.Select(a => new
            {
                resourceId = identifiers ? a.ResourceId : null,
                resourceSha256 = HashIdentifier(a.ResourceId),
                a.Control,
                a.ActualConfiguration,
                a.Dependencies,
                observedAssignments = a.ObservedAssignments.Select(p => new
                {
                    assignmentId = identifiers ? p.AssignmentId : null,
                    assignmentSha256 = HashIdentifier(p.AssignmentId),
                    scope = identifiers ? p.Scope : null,
                    scopeSha256 = p.Scope is null ? null : HashIdentifier(p.Scope),
                    p.DefinitionReferenceId,
                    p.Inherited,
                    p.ConfiguredEffect,
                    p.EnforcementMode,
                    p.Enrollment,
                    p.EffectivePolicy,
                    p.ReportedCompliance,
                    p.MatchesBaselineParameters,
                    p.PolicyStateTimestamp,
                }),
            }),
        }, json);
        Console.WriteLine($"Offline Azure Policy baseline: {report.Assessments.Count} resource-control assessments.");
        return 0;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
    {
        Console.Error.WriteLine($"Offline Azure Policy baseline assessment failed: {ex.Message}");
        return 2;
    }
}

static string HashIdentifier(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
