using System.Text.Json;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using DocumentFormat.OpenXml.Packaging;

using ArchLucid.Application.Findings;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class FindingVerificationReportExportApplicationServiceTests
{
    private static readonly ScopeContext TestScope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    [Theory]
    [InlineData("legacy", false)]
    [InlineData("contradicted", false)]
    [InlineData("unverified", false)]
    [InlineData("model-agreement", false)]
    [InlineData("self-check", false)]
    [InlineData("unbound-human-review", false)]
    [InlineData("wrong-property", false)]
    [InlineData("missing-evidence", false)]
    [InlineData("verified", true)]
    [InlineData("foreign", false)]
    [InlineData("malformed", false)]
    [InlineData("tls", true)]
    [InlineData("shared-key", true)]
    [InlineData("stale", false)]
    [InlineData("wrong-inventory-snapshot", false)]
    [InlineData("wrong-source-snapshot", false)]
    [InlineData("wrong-manifest", false)]
    [InlineData("missing-snapshot-pin", false)]
    [InlineData("wrong-snapshot-pin", false)]
    [InlineData("mixed-receipts", false)]
    public async Task Exports_render_independent_evidence_only_for_a_verified_source_finding(string scenario, bool includeEvidence)
    {
        Guid runId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        Guid findingsSnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

        Guid resource = Guid.NewGuid(), snapshot = Guid.NewGuid(), row = Guid.NewGuid();
        var outcome = scenario switch
        {
            "contradicted" => PublicNetworkAccessVerificationOutcome.Contradicted,
            "unverified" => PublicNetworkAccessVerificationOutcome.Unverified,
            _ => PublicNetworkAccessVerificationOutcome.Verified,
        };
        DateTime capturedUtc = new(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);
        string allegedVerifier = scenario switch
        {
            "model-agreement" => "independent-model/1",
            "self-check" => "same-generator-self-check/1",
            "unbound-human-review" => "human-adjudication/1",
            _ => InventoryPublicNetworkAccessVerifier.VerifierVersion,
        };
        var verification = new PublicNetworkAccessVerification(resource, outcome,
            snapshot, capturedUtc)
        {
            Evidence = scenario == "missing-evidence" ? null : new(allegedVerifier,
                TestScope.TenantId, TestScope.WorkspaceId,
                scenario == "foreign" ? Guid.NewGuid() : TestScope.ProjectId, row,
                scenario == "wrong-property" ? "unrelatedSetting" : "publicNetworkAccess", 24),
        };
        Finding finding = new()
        {
            FindingId = "finding-1",
            FindingType = AuthorityFindingAuthorityGate.SpecialistReviewFindingType,
            Title = ScopedPublicNetworkAccessVerifier.Title(resource),
            Severity = FindingSeverity.Critical,
        };
        const string tlsKey = AuthorityFindingAuthorityGate.StorageTlsVerificationProperty;
        const string sharedKey = AuthorityFindingAuthorityGate.StorageSharedKeyVerificationProperty;
        string expectedVersion = InventoryPublicNetworkAccessVerifier.VerifierVersion;
        string expectedCoverage = "publicNetworkAccess=Disabled";
        if (scenario is "tls" or "mixed-receipts")
        {
            expectedVersion = StorageMinimumTlsVerification.VerifierVersion;
            expectedCoverage = "minimumTlsVersion=1.2";
            finding.Title = ScopedPublicNetworkAccessVerifier.StorageTlsTitle(resource);
            finding.Properties[ScopedPublicNetworkAccessVerifier.StorageTlsResourceProperty] = resource.ToString("D");
            finding.Properties[ScopedPublicNetworkAccessVerifier.StorageTlsSnapshotProperty] = snapshot.ToString("D");
            finding.Properties[tlsKey] = JsonSerializer.Serialize(new StorageMinimumTlsVerification(
                resource, StorageMinimumTlsOutcome.Verified, snapshot, capturedUtc, row, "1.2")
                { TenantId = TestScope.TenantId, WorkspaceId = TestScope.WorkspaceId, ProjectId = TestScope.ProjectId });
        }
        if (scenario == "shared-key")
        {
            expectedVersion = StorageSharedKeyVerification.CurrentVerifierVersion;
            expectedCoverage = "allowSharedKeyAccess=false";
            finding.Title = ScopedPublicNetworkAccessVerifier.StorageSharedKeyTitle(resource);
            finding.Properties[ScopedPublicNetworkAccessVerifier.StorageSharedKeyResourceProperty] = resource.ToString("D");
            finding.Properties[ScopedPublicNetworkAccessVerifier.StorageSharedKeySnapshotProperty] = snapshot.ToString("D");
            finding.Properties[sharedKey] = JsonSerializer.Serialize(new StorageSharedKeyVerification(
                resource, StorageSharedKeyVerificationOutcome.Verified, snapshot, capturedUtc, row)
                { TenantId = TestScope.TenantId, WorkspaceId = TestScope.WorkspaceId, ProjectId = TestScope.ProjectId, ObservedEnabled = false });
        }
        if (scenario is not ("legacy" or "tls" or "shared-key"))
        {
            finding.Properties[ScopedPublicNetworkAccessVerifier.ResourceProperty] = resource.ToString("D");
            finding.Properties[ScopedPublicNetworkAccessVerifier.SnapshotProperty] =
                (scenario == "wrong-inventory-snapshot" ? Guid.NewGuid() : snapshot).ToString("D");
            finding.Properties[ArchitectureIntelligenceProductPublishService.InventoryVerificationProperty] =
                scenario == "malformed" ? "{" : JsonSerializer.Serialize(verification);
        }

        InMemoryFindingVerificationReportRepository repository = new();
        FindingVerificationReportRecord record = await repository.AppendAsync(
            new FindingVerificationReportAppend
            {
                TenantId = TestScope.TenantId,
                WorkspaceId = TestScope.WorkspaceId,
                ScopeProjectId = TestScope.ProjectId,
                RunId = runId,
                SourceManifestHash = "sha256-sealed",
                SourceFindingsSnapshotId = findingsSnapshotId,
                TriggeredByUserId = "operator@test",
                Results =
                [
                    new FindingVerificationResultAppend
                    {
                        FindingId = "finding-1",
                        Status = FindingVerificationStatus.Materialized,
                        TraceText = "RV-003",
                    },
                ],
            },
            CancellationToken.None);

        Mock<IAuthorityQueryService> authorityQuery = new();
        authorityQuery
            .Setup(service => service.GetRunDetailAsync(TestScope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new RunDetailDto
                {
                    Run = new RunRecord { RunId = runId },
                    FindingsSnapshot = new FindingsSnapshot
                    {
                        FindingsSnapshotId = scenario == "wrong-source-snapshot" ? Guid.NewGuid() : findingsSnapshotId,
                        CreatedUtc = capturedUtc.AddHours(scenario == "stale" ? 25 : 1),
                        Findings = [finding],
                    },
                    GoldenManifest = new ManifestDocument
                    {
                        ManifestHash = scenario == "wrong-manifest" ? "different-seal" : "sha256-sealed",
                        FindingsSnapshotId = scenario switch
                        {
                            "missing-snapshot-pin" => Guid.Empty,
                            "wrong-snapshot-pin" => Guid.NewGuid(),
                            _ => findingsSnapshotId,
                        },
                    },
                });

        FindingVerificationReportExportApplicationService sut = new(
            repository,
            authorityQuery.Object,
            new FindingVerificationReportExportService());

        byte[] bytes = await sut.ExportMarkdownAsync(
            TestScope,
            runId,
            record.ReportId,
            CancellationToken.None);

        string markdown = System.Text.Encoding.UTF8.GetString(bytes);
        markdown.Should().Contain("finding-1");
        if (scenario is "wrong-manifest" or "wrong-source-snapshot" or "missing-snapshot-pin" or "wrong-snapshot-pin")
            markdown.Should().NotContain(finding.Title);
        else
            markdown.Should().Contain(finding.Title);

        var query = new FindingVerificationReportQueryService(repository, authorityQuery.Object);
        FindingVerificationReportResponse report = Assert.IsType<FindingVerificationReportResponse>(
            await query.GetReportAsync(TestScope, runId, record.ReportId));
        FindingVerificationResultResponse result = Assert.Single(report.Results);
        result.Status.Should().Be(FindingVerificationStatus.Materialized);
        result.TraceText.Should().Be("RV-003");
        if (includeEvidence)
        {
            var proof = Assert.IsType<FindingVerificationProvenance>(result.VerificationProvenance);
            Assert.Equal(proof, Assert.Single(result.VerificationProvenanceRecords!));
            proof.SubjectId.Should().Be("finding-1");
            proof.SourceSnapshotId.Should().Be(findingsSnapshotId);
            proof.EvidenceSnapshotId.Should().Be(snapshot);
            proof.EvidenceRowId.Should().Be(row);
            proof.Independence.Should().Be(VerificationIndependenceKind.Independent);
            proof.Method.Should().Be(VerificationMethodKind.DeterministicEvidence);
            proof.Outcome.Should().Be(VerificationEvidenceOutcome.Supported);
            proof.VerifierVersion.Should().Be(expectedVersion);
            $"{proof.PropertyKey}={proof.ObservedValue}".Should().Be(expectedCoverage);
        }
        else
        {
            result.VerificationProvenance.Should().BeNull();
            JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web))
                .Should().NotContain("verificationProvenance");
        }

        byte[] docx = await sut.ExportDocxAsync(TestScope, runId, record.ReportId);
        using var stream = new MemoryStream(docx);
        using var document = WordprocessingDocument.Open(stream, false);
        string docxText = document.MainDocumentPart!.Document.Body!.InnerText;
        if (scenario == "verified")
        {
            string expectedSentence =
                $"Azure inventory recorded public network access as disabled on {resource:D} at 10:00 UTC on Nov. 24. Live connectivity was not tested.";
            docxText.Should().Contain(expectedSentence);
        }

        foreach (string output in new[] { markdown, docxText })
        {
            if (includeEvidence)
                output.Should().Contain(expectedVersion).And.Contain(row.ToString("D"))
                    .And.Contain(snapshot.ToString("D")).And.Contain(TestScope.ProjectId.ToString("D"))
                    .And.Contain($"Coverage: {expectedCoverage}.")
                    .And.Contain(result.VerificationProvenance!.Limitations)
                    .And.Contain("Independent deterministic verification")
                    .And.Contain("Machine-readable verification provenance (schema version 1)")
                    .And.Contain("\"schemaVersion\": 1")
                    .And.Contain("\"findingId\": \"finding-1\"");
            else
                output.Should().NotContain("Verification provenance from the source findings")
                    .And.NotContain("Machine-readable verification provenance (schema version 1)")
                    .And.NotContain(InventoryPublicNetworkAccessVerifier.VerifierVersion)
                    .And.NotContain(allegedVerifier);
            if (!includeEvidence)
                output.Should().NotContain("Live connectivity was not tested.");
        }
    }

    [Fact]
    public void Standalone_evidence_sentence_uses_sealed_display_name_without_inventory_lookup()
    {
        Guid resource = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var proof = new FindingVerificationProvenance(
            VerificationSubjectKind.Finding,
            "finding-1",
            VerificationMethodKind.DeterministicEvidence,
            VerificationIndependenceKind.Independent,
            VerificationEvidenceOutcome.Supported,
            InventoryPublicNetworkAccessVerifier.VerifierVersion,
            TestScope.TenantId,
            TestScope.WorkspaceId,
            TestScope.ProjectId,
            Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            Guid.NewGuid(),
            resource,
            Guid.NewGuid(),
            new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc),
            24,
            "publicNetworkAccess",
            "Disabled",
            "The result concerns only this property at capture time and does not establish network reachability or live state.");
        Finding finding = new()
        {
            FindingId = "finding-1",
            Properties = new Dictionary<string, string>
            {
                [FindingVerificationReportProvenance.SealedInventoryResourceDisplayNamePropertyKey] = "orders-prod",
            },
        };

        string? sentence = FindingVerificationReportProvenance.FormatStandaloneEvidenceSentence(proof, finding);

        sentence.Should().Be(
            "Azure inventory recorded public network access as disabled on orders-prod at 10:00 UTC on Nov. 24. Live connectivity was not tested.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Report_and_exports_agree_on_stored_self_check_and_reject_unbound_records(bool foreignProject)
    {
        Guid runId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        Guid findingsSnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        Guid evidenceSnapshot = Guid.NewGuid();
        Guid evidenceRow = Guid.NewGuid();
        JsonSerializerOptions json = new(JsonSerializerDefaults.Web);

        FindingVerificationProvenance selfCheck = new(
            VerificationSubjectKind.Finding,
            "finding-self",
            VerificationMethodKind.SelfCheck,
            VerificationIndependenceKind.SameGenerator,
            VerificationEvidenceOutcome.Supported,
            "same-generator-self-check/1",
            TestScope.TenantId,
            TestScope.WorkspaceId,
            TestScope.ProjectId,
            findingsSnapshotId,
            evidenceSnapshot,
            null,
            evidenceRow,
            DateTime.UnixEpoch,
            24,
            null,
            null,
            "Synthetic self-check only.");

        Finding selfFinding = new()
        {
            FindingId = "finding-self",
            Title = "Self-checked advisory",
            Severity = FindingSeverity.Warning,
            Properties = new Dictionary<string, string>
            {
                [FindingPropertyKeys.VerificationProvenanceV1] = JsonSerializer.Serialize(
                    foreignProject ? selfCheck with { ProjectId = Guid.NewGuid() } : selfCheck, json),
            },
        };

        FindingVerificationProvenance masquerade = selfCheck with
        {
            SubjectId = "finding-fake-inventory",
            Method = VerificationMethodKind.DeterministicEvidence,
            Independence = VerificationIndependenceKind.Independent,
            VerifierVersion = InventoryPublicNetworkAccessVerifier.VerifierVersion,
            PropertyKey = "publicNetworkAccess",
            ObservedValue = "Disabled",
            CloudResourceId = Guid.NewGuid(),
        };

        Finding fakeInventoryFinding = new()
        {
            FindingId = "finding-fake-inventory",
            Title = "Attempted inventory masquerade",
            Severity = FindingSeverity.Critical,
            Properties = new Dictionary<string, string>
            {
                [FindingPropertyKeys.VerificationProvenanceV1] = JsonSerializer.Serialize(masquerade, json),
            },
        };

        InMemoryFindingVerificationReportRepository repository = new();
        FindingVerificationReportRecord record = await repository.AppendAsync(
            new FindingVerificationReportAppend
            {
                TenantId = TestScope.TenantId,
                WorkspaceId = TestScope.WorkspaceId,
                ScopeProjectId = TestScope.ProjectId,
                RunId = runId,
                SourceManifestHash = "sha256-sealed",
                SourceFindingsSnapshotId = findingsSnapshotId,
                TriggeredByUserId = "operator@test",
                Results =
                [
                    new FindingVerificationResultAppend
                    {
                        FindingId = "finding-self",
                        Status = FindingVerificationStatus.NotVerifiable,
                        TraceText = "Self-check trace",
                    },
                    new FindingVerificationResultAppend
                    {
                        FindingId = "finding-fake-inventory",
                        Status = FindingVerificationStatus.Materialized,
                        TraceText = "Masquerade trace",
                    },
                ],
            },
            CancellationToken.None);

        Mock<IAuthorityQueryService> authorityQuery = new();
        authorityQuery
            .Setup(service => service.GetRunDetailAsync(TestScope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new RunDetailDto
                {
                    Run = new RunRecord { RunId = runId },
                    FindingsSnapshot = new FindingsSnapshot
                    {
                        FindingsSnapshotId = findingsSnapshotId,
                        CreatedUtc = DateTime.UnixEpoch,
                        Findings = [selfFinding, fakeInventoryFinding],
                    },
                    GoldenManifest = new ManifestDocument { ManifestHash = "sha256-sealed", FindingsSnapshotId = findingsSnapshotId },
                });

        FindingVerificationReportExportApplicationService sut = new(
            repository,
            authorityQuery.Object,
            new FindingVerificationReportExportService());

        string markdown = System.Text.Encoding.UTF8.GetString(
            await sut.ExportMarkdownAsync(TestScope, runId, record.ReportId, CancellationToken.None));

        var query = new FindingVerificationReportQueryService(repository, authorityQuery.Object);
        var report = Assert.IsType<FindingVerificationReportResponse>(await query.GetReportAsync(TestScope, runId, record.ReportId));
        var self = Assert.Single(report.Results, row => row.FindingId == "finding-self");
        var fake = Assert.Single(report.Results, row => row.FindingId == "finding-fake-inventory");
        Assert.Null(self.VerificationProvenance);
        Assert.Null(fake.VerificationProvenance);
        Assert.Null(fake.VerificationProvenanceRecords);

        markdown.Should().Contain("finding-self");
        markdown.Should().NotContain("Independent deterministic verification");
        markdown.Should().NotContain("\"findingId\": \"finding-fake-inventory\"");
        using var document = WordprocessingDocument.Open(
            new MemoryStream(await sut.ExportDocxAsync(TestScope, runId, record.ReportId)), false);
        var docx = document.MainDocumentPart!.Document.Body!.InnerText;
        var wire = JsonSerializer.Serialize(self, json);
        if (foreignProject)
        {
            Assert.Null(self.VerificationProvenanceRecords);
            wire.Should().NotContain("verificationProvenance");
            markdown.Should().NotContain("same-generator-self-check/1");
            docx.Should().NotContain("same-generator-self-check/1");
        }
        else
        {
            Assert.Equal(selfCheck, Assert.Single(self.VerificationProvenanceRecords!));
            wire.Should().Contain("\"verificationProvenanceRecords\"").And.NotContain("\"verificationProvenance\"");
            markdown.Should().Contain("Self-check (not independent) (same-generator-self-check/1)")
                .And.Contain("\"findingId\": \"finding-self\"");
            docx.Should().Contain("Self-check (not independent) (same-generator-self-check/1)")
                .And.Contain("\"findingId\": \"finding-self\"");
        }
    }
}
