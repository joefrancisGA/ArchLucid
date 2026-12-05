using System.Text.Json;

using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

public static class FindingVerificationReportProvenanceExportJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static string? RenderDocumentSection(IReadOnlyList<FindingVerificationReportFindingRow> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        List<object> boundFindings = [];

        foreach (FindingVerificationReportFindingRow finding in findings)
        {
            if (finding.VerificationProvenance is not { Count: > 0 } records)
            {
                continue;
            }

            boundFindings.Add(new
            {
                findingId = finding.FindingId,
                verificationRecords = records,
            });
        }

        if (boundFindings.Count == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(new
        {
            schemaVersion = FindingVerificationProvenance.CurrentSchemaVersion,
            findings = boundFindings,
        }, Options);
    }
}