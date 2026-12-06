using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

using ArchLucid.Application.Findings;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Tests.Findings;

public sealed class FindingVerificationProvenanceExportTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Markdown_and_Word_preserve_method_and_scope_without_claiming_deterministic_proof(bool packageRenderer)
    {
        var self = Receipt(VerificationMethodKind.SelfCheck, VerificationIndependenceKind.SameGenerator);
        var claim = new PinnedFindingClaim("model-finding", self.TenantId, self.WorkspaceId, self.ProjectId,
            self.SourceSnapshotId, self.EvidenceSnapshotId!.Value, self.EvidenceRowId!.Value,
            new string('a', 64), new string('b', 64), DateTime.UnixEpoch);
        var generator = new ClaimVerifierExecution(Guid.NewGuid(), "provider", "generator", "generator-v1", false);
        var reviewer = new ClaimVerifierExecution(Guid.NewGuid(), "provider", "reviewer", "model-v2", false);
        var modelReceipt = IndependentFindingVerificationReceipt.TryCreate(claim, generator,
            new(claim, reviewer, VerificationEvidenceOutcome.Supported, DateTime.UnixEpoch.AddMinutes(1)));
        Assert.NotNull(modelReceipt);
        var model = modelReceipt.Provenance;
        var human = self with
        {
            SubjectId = "human-finding",
            Method = VerificationMethodKind.HumanAdjudication,
            Independence = VerificationIndependenceKind.Unknown,
            VerifierVersion = "review-v3",
        };
        FindingVerificationReportExportService service = packageRenderer
            ? new(new PackageFindingVerificationReportDocxRenderer())
            : new();
        var document = new FindingVerificationReportDocumentModel
        {
            ReportId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            SourceManifestHash = "test-manifest",
            ReportHash = "test-report",
            Summary = new(),
            CreatedUtc = DateTime.UnixEpoch,
            Findings = [Row(self), Row(model), Row(human)],
        };
        var markdown = Encoding.UTF8.GetString(service.RenderMarkdown(document));
        using var archive = new ZipArchive(new MemoryStream(service.RenderDocx(document)));
        using var xml = archive.GetEntry("word/document.xml")!.Open();
        var wordDocument = XDocument.Load(xml);
        var word = string.Join(" ", wordDocument.Descendants()
            .Where(element => element.Name.LocalName == "t").Select(element => element.Value));

        foreach (string content in new[] { markdown, word })
        {
            Assert.Contains("Machine-readable verification provenance (schema version 1)", content);
            Assert.Contains("\"schemaVersion\": 1", content);
            Assert.Contains("Verification provenance from the source findings", content);
            Assert.Contains("Self-check (not independent) (generator-v1)", content);
            Assert.Contains("Independent model assessment (model-v2)", content);
            Assert.Contains("Human adjudication (review-v3)", content);
            Assert.Contains($"Scope {self.TenantId:D} / {self.WorkspaceId:D} / {self.ProjectId:D}", content);
            Assert.Contains($"snapshot {self.SourceSnapshotId:D}", content);
            Assert.Contains($"evidence row {self.EvidenceRowId:D}", content);
            Assert.Contains("Outcome: Supported.", content);
            Assert.Contains("Not deterministic proof.", content);
            Assert.DoesNotContain("Independent deterministic verification", content);
        }

        // Both outcomes support their claims. Agreement must not change the identity or
        // independence of either verifier, or move a proof to the wrong exported finding.
        AssertMethodAtFinding(self.SubjectId, "Self-check (not independent)", "Independent model assessment");
        AssertMethodAtFinding(model.SubjectId, "Independent model assessment", "Self-check (not independent)");

        void AssertMethodAtFinding(string id, string method, string otherMethod)
        {
            string prefix = $"- {id}: ";
            string markdownRow = Assert.Single(markdown.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None),
                line => line.StartsWith(prefix, StringComparison.Ordinal));
            Assert.StartsWith(prefix + method, markdownRow);
            Assert.Contains("Outcome: Supported.", markdownRow);
            Assert.Contains("Not deterministic proof.", markdownRow);
            Assert.DoesNotContain(otherMethod, markdownRow);

            static string NormalizeWordCellText(XElement cell)
            {
                // Word often splits text across multiple <w:t> nodes (e.g., for styling changes).
                // Join with spaces and normalize whitespace to avoid losing word boundaries.
                string joined = string.Join(" ", cell.Descendants()
                    .Where(text => text.Name.LocalName == "t")
                    .Select(text => text.Value));

                return string.Join(" ",
                    joined.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            }

            string[] wordRow = Assert.Single(wordDocument.Descendants()
                .Where(element => element.Name.LocalName == "tr")
                .Select(row => row.Elements().Where(cell => cell.Name.LocalName == "tc")
                    .Select(NormalizeWordCellText).ToArray()),
                cells => cells.Length == 2 && cells[0].Trim() == id);
            Assert.StartsWith(method, wordRow[1]);
            Assert.Contains("Outcome: Supported.", wordRow[1]);
            Assert.Contains("Not deterministic proof.", wordRow[1]);
            Assert.DoesNotContain(otherMethod, wordRow[1]);
        }
    }

    [Fact]
    public void Model_method_without_independence_and_unknown_schema_do_not_claim_authority()
    {
        var record = Receipt(VerificationMethodKind.IndependentModel, VerificationIndependenceKind.Unknown);
        Assert.Contains("independence not established", FindingVerificationReportProvenance.Format(record));
        Assert.Null(FindingVerificationReportProvenance.Format(record with { SchemaVersion = 99 }));
    }

    [Fact]
    public void Retained_provenance_names_a_retired_verifier_without_reclassifying_the_receipt()
    {
        var historical = Receipt(VerificationMethodKind.IndependentModel, VerificationIndependenceKind.Independent) with
        {
            VerifierVersion = "retired-exact-2024.1",
        };
        byte[] retained = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(historical);
        var reopened = Assert.IsType<FindingVerificationProvenance>(
            System.Text.Json.JsonSerializer.Deserialize<FindingVerificationProvenance>(retained));
        string description = Assert.IsType<string>(FindingVerificationReportProvenance.Format(reopened));
        Assert.Contains("Independent model assessment (retired-exact-2024.1)", description);
        Assert.Contains("Not deterministic proof.", description);
        Assert.Equal(historical.SourceSnapshotId, reopened.SourceSnapshotId);
        Assert.Equal(historical.EvidenceRowId, reopened.EvidenceRowId);
        Assert.Null(FindingVerificationReportProvenance.Format(reopened with { SchemaVersion = 99 }));
    }

    private static FindingVerificationReportFindingRow Row(FindingVerificationProvenance row) => new()
    {
        FindingId = row.SubjectId,
        Status = "Not verifiable",
        TraceText = "Synthetic review",
        VerificationProvenance = [row],
        IndependentVerification = FindingVerificationReportProvenance.Format(row),
    };

    private static FindingVerificationProvenance Receipt(VerificationMethodKind method, VerificationIndependenceKind independence) =>
        new(VerificationSubjectKind.Finding, "self-finding", method, independence,
            VerificationEvidenceOutcome.Supported, "generator-v1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), null, null, null, null, "Scoped fixture only.");
}
