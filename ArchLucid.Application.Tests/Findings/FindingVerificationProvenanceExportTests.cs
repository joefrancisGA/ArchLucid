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
    [Fact]
    public void Markdown_and_Word_preserve_method_and_scope_without_claiming_deterministic_proof()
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
        var service = new FindingVerificationReportExportService();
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
        var word = string.Join(" ", XDocument.Load(xml).Descendants()
            .Where(element => element.Name.LocalName == "t").Select(element => element.Value));

        foreach (string content in new[] { markdown, word })
        {
            Assert.Contains("Verification provenance from the source findings", content);
            Assert.Contains("Self-check (not independent) (generator-v1)", content);
            Assert.Contains("Independent model assessment (model-v2)", content);
            Assert.Contains("Human adjudication (review-v3)", content);
            Assert.Contains($"Scope {self.TenantId:D} / {self.WorkspaceId:D} / {self.ProjectId:D}", content);
            Assert.Contains($"snapshot {self.SourceSnapshotId:D}", content);
            Assert.Contains($"evidence row {self.EvidenceRowId:D}", content);
            Assert.Contains("Outcome: Supported. Not deterministic proof.", content);
            Assert.DoesNotContain("Independent deterministic verification", content);
        }
    }

    [Fact]
    public void Model_method_without_independence_and_unknown_schema_do_not_claim_authority()
    {
        var record = Receipt(VerificationMethodKind.IndependentModel, VerificationIndependenceKind.Unknown);
        Assert.Contains("independence not established", FindingVerificationReportProvenance.Format(record));
        Assert.Null(FindingVerificationReportProvenance.Format(record with { SchemaVersion = 99 }));
    }

    private static FindingVerificationReportFindingRow Row(FindingVerificationProvenance row) => new()
    {
        FindingId = row.SubjectId,
        Status = "Not verifiable",
        TraceText = "Synthetic review",
        IndependentVerification = FindingVerificationReportProvenance.Format(row),
    };

    private static FindingVerificationProvenance Receipt(VerificationMethodKind method, VerificationIndependenceKind independence) =>
        new(VerificationSubjectKind.Finding, "self-finding", method, independence,
            VerificationEvidenceOutcome.Supported, "generator-v1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), null, null, null, null, "Scoped fixture only.");
}
