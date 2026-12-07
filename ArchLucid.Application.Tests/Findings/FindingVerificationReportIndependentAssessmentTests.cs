using System.Text;

using ArchLucid.Application.Findings;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using DocumentFormat.OpenXml.Packaging;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class FindingVerificationReportIndependentAssessmentTests
{
    [Theory]
    [InlineData("bound", true)]
    [InlineData("retired-verifier", true)]
    [InlineData("other-project", false)]
    [InlineData("other-snapshot", false)]
    [InlineData("other-finding", false)]
    [InlineData("wrong-seal", false)]
    [InlineData("ambiguous-finding", false)]
    [InlineData("same-generator", false)]
    public async Task Export_includes_only_an_exact_source_bound_typed_assessment(string scenario, bool expected)
    {
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid source = Guid.NewGuid(), run = Guid.NewGuid(), inventory = Guid.NewGuid(), evidence = Guid.NewGuid();
        const string subject = "advisory-finding";
        const string manifest = "sealed-manifest";
        var repository = new InMemoryFindingVerificationReportRepository();
        var record = await repository.AppendAsync(new FindingVerificationReportAppend
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ScopeProjectId = scope.ProjectId,
            RunId = run, SourceManifestHash = manifest, SourceFindingsSnapshotId = source,
            TriggeredByUserId = "fixture-operator",
            Results = [new() { FindingId = subject, Status = FindingVerificationStatus.Materialized, TraceText = "original trace" }],
        }, CancellationToken.None);

        var reading = new Mock<IAuthorityQueryService>(MockBehavior.Strict);
        var finding = new Finding { FindingId = subject, Title = "Pinned advisory finding", Severity = FindingSeverity.Critical };
        reading.Setup(service => service.GetRunDetailAsync(scope, run, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord { RunId = run },
                FindingsSnapshot = new FindingsSnapshot
                {
                    FindingsSnapshotId = source,
                    CreatedUtc = DateTime.UnixEpoch,
                    Findings = scenario == "ambiguous-finding" ? [finding, new Finding { FindingId = subject }] : [finding],
                },
                GoldenManifest = new ManifestDocument
                {
                    ManifestHash = scenario == "wrong-seal" ? "other" : manifest,
                    FindingsSnapshotId = source,
                },
            });

        var claim = new PinnedFindingClaim(scenario == "other-finding" ? "another-finding" : subject,
            scope.TenantId, scope.WorkspaceId, scenario == "other-project" ? Guid.NewGuid() : scope.ProjectId,
            scenario == "other-snapshot" ? Guid.NewGuid() : source, inventory, evidence,
            new string('a', 64), new string('b', 64), DateTime.UnixEpoch);
        var generator = new ClaimVerifierExecution(Guid.NewGuid(), "fixture", "generator-family", "1", false);
        string verifierVersion = scenario == "retired-verifier" ? "retired-engine-2024.1" : "2";
        var verifier = new ClaimVerifierExecution(Guid.NewGuid(), "fixture", "separate-reviewer-family", verifierVersion, false);
        var receipt = Assert.IsType<IndependentFindingVerificationReceipt>(
            IndependentFindingVerificationReceipt.TryCreate(claim, generator,
                new(claim, verifier, VerificationEvidenceOutcome.Contradicted, DateTime.UnixEpoch.AddMinutes(1))));

        var sut = new FindingVerificationReportExportApplicationService(repository, reading.Object,
            new FindingVerificationReportExportService());
        // The same-generator execution cannot produce an independent receipt, even if its opinion agrees.
        // Exercise both no-receipt download paths as controls; the public surface never accepts a claim.
        var selfCheck = IndependentFindingVerificationReceipt.TryCreate(claim, generator,
            new(claim, generator, VerificationEvidenceOutcome.Contradicted, DateTime.UnixEpoch.AddMinutes(1)));
        Assert.Null(selfCheck);

        string markdown = Encoding.UTF8.GetString(scenario == "same-generator"
            ? await sut.ExportMarkdownAsync(scope, run, record.ReportId)
            : await sut.ExportMarkdownWithIndependentAssessmentAsync(scope, run, record.ReportId, receipt));
        byte[] bytes = scenario == "same-generator"
            ? await sut.ExportDocxAsync(scope, run, record.ReportId)
            : await sut.ExportDocxWithIndependentAssessmentAsync(scope, run, record.ReportId, receipt);
        using var stream = new MemoryStream(bytes);
        using var document = WordprocessingDocument.Open(stream, false);
        var word = document.MainDocumentPart!.Document.Body!.InnerText;

        foreach (string output in new[] { markdown, word })
        {
            Assert.Contains("Materialized", output);
            Assert.Contains("original trace", output);
            Assert.DoesNotContain("Independent deterministic verification", output);

            if (expected)
            {
                Assert.Contains($"Independent model assessment ({verifierVersion})", output);
                Assert.Contains("Outcome: Contradicted", output);
                Assert.Contains("Not deterministic proof", output);
                Assert.Contains(evidence.ToString("D"), output);
                Assert.Contains(scope.ProjectId.ToString("D"), output);
            }
            else
            {
                Assert.DoesNotContain("Independent model assessment", output);
                Assert.DoesNotContain(evidence.ToString("D"), output);
            }
        }

        var retained = await repository.GetByIdAsync(scope, record.ReportId, CancellationToken.None);
        Assert.Equal(record.ReportHash, retained!.ReportHash);
        Assert.Equal(FindingVerificationStatus.Materialized, Assert.Single(retained.Results).Status);
    }
}
