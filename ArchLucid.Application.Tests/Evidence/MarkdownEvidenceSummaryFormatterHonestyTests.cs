using ArchLucid.Application.Evidence;
using ArchLucid.Contracts.Agents;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Evidence;

[Trait("Category", "Unit")]
public sealed class MarkdownEvidenceSummaryFormatterHonestyTests
{
    [Fact]
    public void FormatMarkdown_blank_request_identity_fields_use_not_stored_sentences()
    {
        MarkdownEvidenceSummaryFormatter sut = new();
        AgentEvidencePackage evidence = new()
        {
            SystemName = "  ",
            Environment = "",
            CloudProvider = "",
            Request = new RequestEvidence { Description = "\t" },
        };

        string markdown = sut.FormatMarkdown(evidence);

        markdown.Should().Contain($"System Name: {MarkdownEvidenceSummaryExportHonesty.SystemNameNotStored}");
        markdown.Should().Contain($"Environment: {MarkdownEvidenceSummaryExportHonesty.EnvironmentNotStored}");
        markdown.Should().Contain($"Cloud Provider: {MarkdownEvidenceSummaryExportHonesty.CloudProviderNotStored}");
        markdown.Should().Contain($"Description: {MarkdownEvidenceSummaryExportHonesty.DescriptionNotStored}");
    }

    [Fact]
    public void FormatMarkdown_nested_policy_and_pattern_fields_emit_not_stored_when_empty()
    {
        MarkdownEvidenceSummaryFormatter sut = new();
        AgentEvidencePackage evidence = new()
        {
            SystemName = "Sys",
            Environment = "prod",
            CloudProvider = "Azure",
            Request = new RequestEvidence { Description = "desc" },
            Policies =
            [
                new PolicyEvidence
                {
                    Title = "",
                    PolicyId = " ",
                    Summary = "",
                },
            ],
            Patterns =
            [
                new PatternEvidence
                {
                    Name = " ",
                    PatternId = "",
                    Summary = "",
                },
            ],
            Notes = [new EvidenceNote { NoteType = "", Message = "" }],
        };

        string markdown = sut.FormatMarkdown(evidence);

        markdown.Should().Contain(MarkdownEvidenceSummaryExportHonesty.PolicyTitleNotStored);
        markdown.Should().Contain(MarkdownEvidenceSummaryExportHonesty.RequiredControlsNotStored);
        markdown.Should().Contain(MarkdownEvidenceSummaryExportHonesty.ApplicableCapabilitiesNotStored);
        markdown.Should().Contain(MarkdownEvidenceSummaryExportHonesty.NoteMessageNotStored);
    }

    [Fact]
    public void FormatMarkdown_service_catalog_distinguishes_stored_summary_from_missing_fields()
    {
        AgentEvidencePackage evidence = new()
        {
            SystemName = "Example",
            Request = new RequestEvidence { Description = "Example request" },
            ServiceCatalog =
            [
                new ServiceCatalogEvidence
                {
                    ServiceName = "Example queue",
                    Category = " ",
                    Summary = "Durable message storage.",
                    Tags = ["regional"],
                },
            ],
        };

        string markdown = new MarkdownEvidenceSummaryFormatter().FormatMarkdown(evidence);

        markdown.Should().Contain("### Service Catalog Hints");
        markdown.Should().Contain("**Example queue**");
        markdown.Should().Contain("Category: Service category was not stored.");
        markdown.Should().Contain("Summary: Durable message storage.");
        markdown.Should().Contain("Recommended Use Cases: Recommended use cases were not stored.");
        markdown.Should().Contain(evidence.ServiceCatalog[0].Tags[0]);
    }
}
