using System.Reflection;

using ArchLucid.Application.Findings;
using ArchLucid.Application.Integrations.Itsm;
using ArchLucid.Application.Reporting;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.ApplicationPorts.Findings;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

using static ArchLucid.Application.Tests.Integrations.Itsm.Outbound.ItsmOutboundConnectorTestFixture;

namespace ArchLucid.Application.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureRunFindingsCsvFormatterTests
{
    [Fact]
    public void BuildCsvContent_includes_unique_authority_decision_grade_rows_without_inventing_agent_provenance()
    {
        var detail = new ArchitectureRunDetail { Results = [new AgentResult
        {
            Findings = [new ArchitectureFinding { FindingId = "shared", Message = "original agent", Classification = FindingClassification.DecisionGradeFinding }],
        }] };
        var authority = new Finding
        {
            FindingId = "native", Title = "Native scoped observation", EvidenceRefs = ["evidence/1"],
            Classification = FindingClassification.DecisionGradeFinding,
        };

        var additional = ArchitectureRunFindingsCsvFormatter.SelectAdditionalAuthorityFindings(detail,
        [
            authority, authority,
            new Finding { FindingId = "shared", Title = "duplicate", Classification = FindingClassification.DecisionGradeFinding },
            new Finding { FindingId = "check", Title = "checklist only", Classification = FindingClassification.ChecklistCoverage },
        ]);
        Assert.Same(authority, Assert.Single(additional));

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail, authorityFindings: additional);

        csv.Should().Contain("original agent").And.Contain("Native scoped observation").And.Contain("evidence/1");
        csv.Should().NotContain("duplicate").And.NotContain("checklist only");
        csv.Should().Contain("native,Result id was not stored.,Task id was not stored.,Source agent was not stored.");
    }

    [Fact]
    public void BuildCsvContent_with_no_results_emits_header_only()
    {
        ArchitectureRunDetail detail = new() { Results = [] };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail);

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.NoChecklistCoverageRowsOmittedLine);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.NoDecisionGradeFindingsReviewerLine);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.HeaderLine);
        ArchitectureRunFindingsCsvFormatter.CountFindingsInDetail(detail).Should().Be(0);
    }

    [Fact]
    public void BuildCsvContent_with_null_results_emits_findings_not_stored_line()
    {
        ArchitectureRunDetail detail = new();
        FieldInfo? resultsField = typeof(ArchitectureRunDetail).GetField(
            "results",
            BindingFlags.Instance | BindingFlags.NonPublic);
        resultsField.Should().NotBeNull();
        resultsField!.SetValue(detail, null);

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail);

        csv.Should().StartWith(ArchitectureRunFindingsCsvFormatter.FindingsNotStoredReviewerLine);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.HeaderLine);
    }

    [Fact]
    public void FormatSeverityForExport_pairs_stored_enum_with_reviewer_label()
    {
        ArchitectureRunFindingsCsvFormatter.FormatSeverityForExport(FindingSeverity.Error)
            .Should()
            .Be("Stored severity: Error. Reviewer label: Error.");
    }

    [Fact]
    public void FormatSeverityForExport_uses_workspace_severity_labels_not_legacy_high_medium_low()
    {
        ArchitectureRunFindingsCsvFormatter.FormatSeverityForExport(FindingSeverity.Warning)
            .Should()
            .Be("Stored severity: Warning. Reviewer label: Warning.");
        ArchitectureRunFindingsCsvFormatter.FormatSeverityForExport(FindingSeverity.Info)
            .Should()
            .Be("Stored severity: Info. Reviewer label: Info.");
    }

    [Fact]
    public void FormatSeverityForExport_labels_unstored_severity_on_finding()
    {
        ArchitectureFinding finding = new()
        {
            Severity = FindingSeverity.Critical,
            SeverityStored = false,
        };

        ArchitectureRunFindingsCsvFormatter.FormatSeverityForExport(finding)
            .Should()
            .Be("Severity was not stored.");
    }

    [Fact]
    public void BuildCsvContent_exports_evaluation_confidence_when_agent_confidence_is_absent()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-eval",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "msg",
            EvaluationConfidenceScore = 88,
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain("Evaluation confidence score: 88");
    }

    [Fact]
    public void BuildCsvContent_distinguishes_missing_itsm_row_from_empty_provider_when_enrichment_loaded()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-no-track",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Info,
            Category = "cat",
            Message = "msg",
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(
            new ArchitectureRunDetail { Results = [result] },
            trackingByFindingId: new Dictionary<string, RunFindingExternalTrackingProjection>(StringComparer.Ordinal));

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.NoItsmTrackingRowStoredLabel);
        csv.Should().NotContain("ITSM provider was not stored.");
    }

    [Fact]
    public void BuildCsvContent_flattens_findings_and_escapes_special_characters()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-1",
            Classification = FindingClassification.DecisionGradeFinding,
            SourceAgent = AgentType.Compliance,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "Say \"hello\", line1\nline2",
            IsMuted = true,
            MuteReason = "noise",
            ConfidenceScore = 0.5
        };

        AgentResult result = new()
        {
            ResultId = "r-9",
            TaskId = "t-2",
            AgentType = AgentType.Compliance,
            Findings = [finding]
        };

        ArchitectureRunDetail detail = new() { Results = [result] };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail);

        csv.Should().Contain("f-1,r-9,t-2,Compliance,Stored severity: Warning. Reviewer label: Warning.,cat,");
        csv.Should().Contain(",muted,noise,Stored confidence score: 0.5,Decision-grade finding,Trust label was not stored.,Trust label reason was not stored.,");
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.TrustLabelHeaderSuffix);

        string escapedMessage = ExportFormatterService.EscapeCsvField(finding.Message);
        csv.Should().Contain(escapedMessage);

        ArchitectureRunFindingsCsvFormatter.CountFindingsInDetail(detail).Should().Be(1);
    }

    [Fact]
    public void BuildCsvContent_appends_external_tracking_columns_when_enrichment_exists()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-itsm",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Critical,
            Category = "security",
            Message = "Rotate keys"
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding]
        };

        ArchitectureRunDetail detail = new() { Results = [result] };

        DateTimeOffset revisit = new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

        Dictionary<string, RunFindingExternalTrackingProjection> tracking = new(StringComparer.Ordinal)
        {
            ["f-itsm"] = new RunFindingExternalTrackingProjection
            {
                Provider = "Jira",
                ExternalKey = "SEC-42",
                ExternalUrl = "https://example.atlassian.net/browse/SEC-42",
                HumanReviewStatus = FindingHumanReviewStatus.Pending,
                LatestDisposition = FindingDisposition.Deferred,
                RevisitDueUtc = revisit,
                ItsmLinkedTicketsSummary = "Jira:SEC-42; ServiceNow:INC001"
            }
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail, tracking);

        csv.Should().Contain(
            "f-itsm,r-1,t-1,Compliance,Stored severity: Critical. Reviewer label: Critical.,security,Policy rule id was not stored.,Rotate keys,"
            + ArchitectureRunFindingsCsvFormatter.EvidenceRefsStoredEmptyLabel
            + ",Estimated savings were not stored.,"
            + ArchitectureRunFindingsCsvFormatter.FindingNotMutedStatusLabel
            + ","
            + ArchitectureRunFindingsCsvFormatter.MuteReasonNotApplicableLabel
            + ","
            + "Confidence score was not stored.,Decision-grade finding,Trust label was not stored.,Trust label reason was not stored.,"
            + "Jira,SEC-42,https://example.atlassian.net/browse/SEC-42,Pending,Deferred,"
            + revisit.ToString("O")
            + ",Jira:SEC-42; ServiceNow:INC001");
    }

    [Fact]
    public void BuildCsvContent_when_tracking_enrichment_loaded_but_row_missing_uses_no_row_label_for_itsm_fields()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-no-row",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "msg"
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding]
        };

        ArchitectureRunDetail detail = new() { Results = [result] };

        Dictionary<string, RunFindingExternalTrackingProjection> tracking = new(StringComparer.Ordinal);

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail, tracking);

        string noRow = ArchitectureRunFindingsCsvFormatter.NoItsmTrackingRowStoredLabel;
        csv.Should().Contain(
            $"Trust label reason was not stored.,{noRow},{noRow},{noRow},");
        csv.Should().Contain($",{noRow}");
    }

    [Fact]
    public void BuildCsvContent_when_tracking_row_exists_but_provider_blank_uses_provider_not_stored()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-blank-provider",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "msg"
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding]
        };

        ArchitectureRunDetail detail = new() { Results = [result] };

        Dictionary<string, RunFindingExternalTrackingProjection> tracking = new(StringComparer.Ordinal)
        {
            ["f-blank-provider"] = new RunFindingExternalTrackingProjection
            {
                Provider = "   ",
                ExternalKey = "KEY-1",
                ExternalUrl = "https://example.test/KEY-1",
                ItsmLinkedTicketsSummary = "KEY-1"
            }
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail, tracking);

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.ExternalProviderStoredEmptyLabel);
        csv.Should().Contain("KEY-1,https://example.test/KEY-1");
        csv.Should().NotContain(ArchitectureRunFindingsCsvFormatter.NoItsmTrackingRowStoredLabel);
    }

    [Fact]
    public void BuildCsvContent_emits_trust_label_columns_when_enriched()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-trust",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "Rule hit",
            PolicyRuleId = "rule-1",
            TrustLabel = nameof(FindingTrustLabel.DeterministicRule),
            TrustLabelReason = "A deterministic policy rule fired; rationale comes from the rule definition.",
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain("DeterministicRule");
        csv.Should().Contain("deterministic policy rule fired");
        csv.Should().Contain("rule-1");
    }

    [Fact]
    public void BuildCsvContent_policy_rule_id_omission_honesty()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-no-rule",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "Gap",
            PolicyRuleId = null,
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.PolicyRuleIdNotStoredLabel);
        csv.Should().Contain("PolicyRuleId");
    }

    [Fact]
    public void BuildCsvContent_blank_finding_id_uses_stored_empty_whitespace_result_id_not_stored()
    {
        AgentResult result = new()
        {
            ResultId = "  ",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings =
            [
                new ArchitectureFinding
                {
                    FindingId = "",
                    Classification = FindingClassification.DecisionGradeFinding,
                    Severity = FindingSeverity.Warning,
                    Category = "security",
                    Message = "Rotate keys",
                },
            ],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.FindingIdStoredEmptyLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.ResultIdStoredEmptyLabel);
    }

    [Fact]
    public void BuildCsvContent_omits_checklist_coverage_rows()
    {
        ArchitectureFinding decisionGrade = new()
        {
            FindingId = "f-decision",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "security",
            Message = "Rotate keys",
        };

        ArchitectureFinding checklist = new()
        {
            FindingId = "f-checklist",
            Severity = FindingSeverity.Info,
            Category = "hygiene",
            Message = "Generic hygiene note",
            Classification = FindingClassification.ChecklistCoverage,
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [decisionGrade, checklist],
        };

        ArchitectureRunDetail detail = new() { Results = [result] };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail);

        csv.Should().Contain("f-decision");
        csv.Should().NotContain("f-checklist");
        ArchitectureRunFindingsCsvFormatter.CountFindingsInDetail(detail).Should().Be(1);
        ArchitectureRunFindingsCsvFormatter.CountOmittedChecklistCoverageFindingsInDetail(detail).Should().Be(1);
        ArchitectureRunFindingsCsvFormatter.CollectFindingIds(detail).Should().BeEquivalentTo(["f-decision"]);
        csv.Should().Contain($"{ArchitectureRunFindingsCsvFormatter.ChecklistCoverageRowsOmittedLinePrefix} 1");
    }

    [Fact]
    public void BuildCsvContent_omits_unclassified_classification_rows()
    {
        ArchitectureFinding decisionGrade = new()
        {
            FindingId = "f-decision",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "security",
            Message = "Rotate keys",
        };

        ArchitectureFinding unclassified = new()
        {
            FindingId = "f-null-class",
            Severity = FindingSeverity.Info,
            Category = "hygiene",
            Message = "Missing gate",
            Classification = null,
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [decisionGrade, unclassified],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain("f-decision");
        csv.Should().NotContain("f-null-class");
        csv.Should().Contain($"{ArchitectureRunFindingsCsvFormatter.UnclassifiedClassificationRowsOmittedLinePrefix} 1");
    }

    [Fact]
    public void BuildCsvContent_states_when_no_checklist_rows_were_omitted()
    {
        ArchitectureRunDetail detail = new() { Results = [] };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail);

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.NoChecklistCoverageRowsOmittedLine);
    }

    [Fact]
    public void FormatFindingStatus_maps_muted_and_not_muted()
    {
        ArchitectureRunFindingsCsvFormatter.FormatFindingStatus(true).Should().Be("muted");
        ArchitectureRunFindingsCsvFormatter.FormatFindingStatus(false)
            .Should()
            .Be(ArchitectureRunFindingsCsvFormatter.FindingNotMutedStatusLabel);
    }

    [Fact]
    public void BuildCsvContent_when_agent_result_findings_list_is_null_emits_findings_list_not_stored_line()
    {
        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
        };

        FieldInfo? findingsField = typeof(AgentResult).GetField(
            "findings",
            BindingFlags.Instance | BindingFlags.NonPublic);
        findingsField.Should().NotBeNull();
        findingsField!.SetValue(result, null);

        ArchitectureRunDetail detail = new() { Results = [result] };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail);

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.FormatAgentResultFindingsListNotStoredReviewerLine(1));
        csv.Should().NotContain(ArchitectureRunFindingsCsvFormatter.NoDecisionGradeFindingsReviewerLine);
    }

    [Fact]
    public void BuildCsvContent_census_counts_multiple_null_findings_lists()
    {
        ArchitectureRunDetail detail = new()
        {
            Results =
            [
                new AgentResult { ResultId = "r-1", TaskId = "t-1", AgentType = AgentType.Compliance },
                new AgentResult { ResultId = "r-2", TaskId = "t-2", AgentType = AgentType.Critic },
            ],
        };

        FieldInfo? findingsField = typeof(AgentResult).GetField(
            "findings",
            BindingFlags.Instance | BindingFlags.NonPublic);
        findingsField.Should().NotBeNull();

        foreach (AgentResult result in detail.Results)
        {
            findingsField!.SetValue(result, null);
        }

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(detail);

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.FormatAgentResultFindingsListNotStoredReviewerLine(2));
    }

    [Fact]
    public void BuildCsvContent_distinguishes_null_empty_and_whitespace_only_evidence_refs()
    {
        ArchitectureFinding nullRefs = new()
        {
            FindingId = "f-null-refs",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Message = "Gap",
        };
        FieldInfo? evidenceRefsField = typeof(ArchitectureFinding).GetField(
            "evidenceRefs",
            BindingFlags.Instance | BindingFlags.NonPublic);
        evidenceRefsField.Should().NotBeNull();
        evidenceRefsField!.SetValue(nullRefs, null);

        ArchitectureFinding emptyRefs = new()
        {
            FindingId = "f-empty-refs",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Message = "Gap",
        };

        ArchitectureFinding whitespaceRefs = new()
        {
            FindingId = "f-ws-refs",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Message = "Gap",
        };
        whitespaceRefs.EvidenceRefs.Add("   ");
        whitespaceRefs.EvidenceRefs.Add("");

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [nullRefs, emptyRefs, whitespaceRefs],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.EvidenceRefsNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.EvidenceRefsStoredEmptyLabel);
    }

    [Fact]
    public void BuildCsvContent_joins_stored_evidence_refs()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-evidence",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Message = "Gap",
        };
        finding.EvidenceRefs.Add("doc:manifest#services");
        finding.EvidenceRefs.Add(" trace:path-1 ");

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain("doc:manifest#services; trace:path-1");
    }

    [Fact]
    public void BuildCsvContent_labels_required_text_empty_and_optional_scalars_not_stored()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-honest",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
        };
        finding.TrustLabel = null!;
        finding.TrustLabelReason = null!;

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        // Required finding text is normalized to empty by the contract. Optional values remain absent.
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.CategoryStoredEmptyLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.FindingMessageStoredEmptyLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.EvidenceRefsStoredEmptyLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.TrustLabelNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.TrustLabelReasonNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.ConfidenceScoreNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.EstimatedSavingsNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.HumanReviewStatusNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.DispositionNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.RevisitTimeNotStoredLabel);
    }

    [Fact]
    public void BuildCsvContent_prefixes_stored_estimated_usd_savings()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-savings",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cost",
            Message = "msg",
            EstimatedUsdSavings = 1250.5m,
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain(
            ArchitectureRunFindingsCsvFormatter.EstimatedUsdSavingsExportPrefix + "1250.5");
    }

    [Fact]
    public void BuildCsvContent_labels_muted_findings_without_mute_reason()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-muted",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "msg",
            IsMuted = true,
        };

        AgentResult result = new()
        {
            ResultId = "r-1",
            TaskId = "t-1",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.MuteReasonNotStoredLabel);
    }

    [Fact]
    public void BuildCsvContent_labels_missing_result_and_task_ids()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-ids",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "msg",
        };

        AgentResult result = new()
        {
            ResultId = "",
            TaskId = " ",
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.ResultIdStoredEmptyLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.TaskIdStoredEmptyLabel);
    }

    [Fact]
    public void BuildCsvContent_null_result_and_task_ids_use_not_stored_labels()
    {
        ArchitectureFinding finding = new()
        {
            FindingId = "f-ids",
            Classification = FindingClassification.DecisionGradeFinding,
            Severity = FindingSeverity.Warning,
            Category = "cat",
            Message = "msg",
        };

        AgentResult result = new()
        {
            AgentType = AgentType.Compliance,
            Findings = [finding],
        };

        result.ResultId = null!;
        result.TaskId = null!;

        string csv = ArchitectureRunFindingsCsvFormatter.BuildCsvContent(new ArchitectureRunDetail { Results = [result] });

        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.ResultIdNotStoredLabel);
        csv.Should().Contain(ArchitectureRunFindingsCsvFormatter.TaskIdNotStoredLabel);
    }

    [Fact]
    public void CollectFindingIds_returns_distinct_ids()
    {
        ArchitectureRunDetail detail = new()
        {
            Results =
            [
                new AgentResult
                {
                    Findings =
                    [
                        new ArchitectureFinding
                        {
                            FindingId = "a",
                            Classification = FindingClassification.DecisionGradeFinding,
                        },
                        new ArchitectureFinding
                        {
                            FindingId = "b",
                            Classification = FindingClassification.DecisionGradeFinding,
                        },
                    ],
                },
                new AgentResult
                {
                    Findings =
                    [
                        new ArchitectureFinding
                        {
                            FindingId = "a",
                            Classification = FindingClassification.DecisionGradeFinding,
                        },
                    ],
                },
            ],
        };

        ArchitectureRunFindingsCsvFormatter.CollectFindingIds(detail).Should().BeEquivalentTo(["a", "b"]);
    }
}
