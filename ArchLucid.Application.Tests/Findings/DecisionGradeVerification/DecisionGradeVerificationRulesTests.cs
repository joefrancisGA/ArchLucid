using ArchLucid.Application.Findings.DecisionGradeVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification;
using ArchLucid.ArtifactSynthesis.FindingVerification.Models;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;
using ArchLucid.Core.Findings;

using DocumentFormat.OpenXml.Packaging;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Findings.DecisionGradeVerification;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DecisionGradeVerificationRulesTests
{
    [Fact]
    public void Explicit_verifier_kind_overrides_engine_heuristics()
    {
        Finding finding = FindingWith("inventory-scan");
        finding.Properties[FindingPropertyKeys.VerifierKind] = "Unverified";

        FindingVerifierRecord record = FindingVerifierKindResolver.Resolve(finding);

        record.Kind.Should().Be(FindingVerifierKind.Unverified);
        record.IsIndependent.Should().BeFalse();
    }

    [Fact]
    public void Human_approval_is_independent()
    {
        Finding finding = FindingWith("agent-draft");
        finding.AgentExecutionTraceId = "trace-1";
        finding.Properties[FindingPropertyKeys.HumanApprovalId] = "approval-9";

        FindingVerifierRecord record = FindingVerifierKindResolver.Resolve(finding);

        record.Kind.Should().Be(FindingVerifierKind.HumanApproval);
        record.IsIndependent.Should().BeTrue();
    }

    [Theory]
    [InlineData("inventory-scan", FindingVerifierKind.InventoryOrIacMatch)]
    [InlineData("terraform-plan", FindingVerifierKind.InventoryOrIacMatch)]
    [InlineData("policy-pack", FindingVerifierKind.DeterministicRule)]
    [InlineData("agent-critic", FindingVerifierKind.ModelSelfCheck)]
    public void Engine_name_selects_verifier_kind(string engineType, FindingVerifierKind expected)
    {
        FindingVerifierRecord record = FindingVerifierKindResolver.Resolve(FindingWith(engineType));

        record.Kind.Should().Be(expected);
    }

    [Fact]
    public void Distinct_critic_is_an_independent_model_even_when_a_trace_exists()
    {
        Finding finding = FindingWith("agent-draft");
        finding.AgentExecutionTraceId = "trace-1";
        finding.Properties[FindingPropertyKeys.CriticEngineId] = "critic-b";

        FindingVerifierRecord record = FindingVerifierKindResolver.Resolve(finding);

        record.Kind.Should().Be(FindingVerifierKind.IndependentModel);
        record.IsIndependent.Should().BeTrue();
    }

    [Fact]
    public void Agent_trace_without_a_critic_is_model_self_check()
    {
        Finding finding = FindingWith("narrative");
        finding.AgentExecutionTraceId = "trace-1";

        FindingVerifierRecord record = FindingVerifierKindResolver.Resolve(finding);

        record.Kind.Should().Be(FindingVerifierKind.ModelSelfCheck);
        record.BuyerLabel.Should().Contain("not an independent verifier");
        record.IsIndependent.Should().BeFalse();
    }

    [Fact]
    public void Matching_critic_catalog_alias_blocks_independent_model_label()
    {
        Finding finding = FindingWith("agent-draft");
        finding.AgentExecutionTraceId = "trace-1";
        finding.Properties[FindingPropertyKeys.GeneratorEngineCatalogAlias] = "azure-gpt-4.1";
        finding.Properties[FindingPropertyKeys.CriticEngineCatalogAlias] = "azure-gpt-4.1";

        FindingVerifierRecord record = FindingVerifierKindResolver.Resolve(finding);

        record.Kind.Should().Be(FindingVerifierKind.ModelSelfCheck);
        record.IsIndependent.Should().BeFalse();
    }

    [Fact]
    public void Distinct_critic_catalog_alias_allows_independent_model_label()
    {
        Finding finding = FindingWith("agent-draft");
        finding.Properties[FindingPropertyKeys.GeneratorEngineCatalogAlias] = "azure-gpt-4.1";
        finding.Properties[FindingPropertyKeys.CriticEngineCatalogAlias] = "azure-gpt-4.1-critic";

        JudgmentEngineIdentity identity = JudgmentEngineIdentityResolver.Resolve(finding);
        FindingVerifierRecord record = FindingVerifierKindResolver.Resolve(finding);

        identity.CriticIsStructurallyIndependent.Should().BeTrue();
        record.Kind.Should().Be(FindingVerifierKind.IndependentModel);
    }

    [Fact]
    public void High_severity_without_refs_does_not_claim_coverage()
    {
        Finding finding = FindingWith("policy-pack");
        finding.Severity = FindingSeverity.Critical;

        FindingEvidenceScopeStatement scope = FindingEvidenceScopeResolver.Resolve(finding);

        scope.Examined.Should().Be(FindingEvidenceScopeStatement.ScopeUnavailable);
        scope.UsesUnavailableScope.Should().BeTrue();
    }

    [Fact]
    public void Cited_refs_are_the_examined_scope()
    {
        Finding finding = FindingWith("policy-pack");
        finding.Severity = FindingSeverity.Warning;
        finding.EvidenceRefs.Add("resource:storage-1");

        FindingEvidenceScopeStatement scope = FindingEvidenceScopeResolver.Resolve(finding);

        scope.Examined.Should().Be("resource:storage-1");
        scope.Omitted.Should().Contain("not examined");
    }

    [Fact]
    public void Missing_probe_is_not_testable_and_does_not_enter_the_substantiated_lane()
    {
        AdversarialFalsificationResult result = AdversarialFalsificationExecutor.Execute(FindingWith("policy-pack"));

        result.Disposition.Should().Be(FalsificationDisposition.NotTestable);
        result.EnteredSubstantiatedLane.Should().BeFalse();
        result.Reason.Should().Be(AdversarialFalsificationExecutor.NoProbeReason);
    }

    [Fact]
    public void Survived_falsification_still_does_not_enter_the_substantiated_lane()
    {
        Finding finding = FindingWith("policy-pack");
        finding.Properties[FindingPropertyKeys.FalsificationDisposition] = "Survived";

        AdversarialFalsificationResult result = AdversarialFalsificationExecutor.Execute(finding);

        result.Disposition.Should().Be(FalsificationDisposition.Survived);
        result.EnteredSubstantiatedLane.Should().BeFalse();
    }

    [Fact]
    public void Inventory_refutation_maps_onto_refuted()
    {
        Finding finding = FindingWith("inventory-scan");
        finding.Properties[FindingPropertyKeys.InventoryFalsificationOutcome] = "Refuted";

        AdversarialFalsificationResult result = AdversarialFalsificationExecutor.Execute(finding);

        result.Disposition.Should().Be(FalsificationDisposition.Refuted);
    }

    [Fact]
    public void High_severity_model_self_check_stays_out_of_the_sealed_lane()
    {
        Finding finding = FindingWith("agent-draft");
        finding.Severity = FindingSeverity.Error;
        finding.AgentExecutionTraceId = "trace-1";
        finding.EvidenceRefs.Add("resource:storage-1");
        finding.Properties[FindingPropertyKeys.FalsificationDisposition] = "Survived";

        DecisionGradeSealDecision decision = Decide(finding);

        decision.Sealed.Should().BeFalse();
        decision.Reason.Should().Contain("no independent verifier");
    }

    [Fact]
    public void High_severity_unresolved_falsification_stays_out_of_the_sealed_lane()
    {
        Finding finding = SealedCandidate();
        finding.Properties.Remove(FindingPropertyKeys.FalsificationDisposition);

        DecisionGradeSealDecision decision = Decide(finding);

        decision.Sealed.Should().BeFalse();
        decision.Reason.Should().Contain("unresolved");
    }

    [Fact]
    public void High_severity_survival_can_pass_the_gate_without_being_substantiated()
    {
        Finding finding = SealedCandidate();

        DecisionGradeSealDecision decision = Decide(finding);
        AdversarialFalsificationResult falsification = AdversarialFalsificationExecutor.Execute(finding);

        decision.Sealed.Should().BeTrue();
        decision.Reason.Should().Contain("does not substantiate");
        falsification.EnteredSubstantiatedLane.Should().BeFalse();
    }

    [Fact]
    public void Empty_pass_says_no_pass_was_recorded()
    {
        VerificationIndependenceSummary summary =
            VerificationIndependenceSummaryCalculator.Calculate([], []);

        summary.VerificationPassExists.Should().BeFalse();
        summary.EvidenceBasis.Should().Be(VerificationIndependenceSummaryCalculator.NoPassRecorded);
        summary.EvidenceBasis.Should().NotContain("%");
    }

    [Fact]
    public void Model_only_findings_are_excluded_from_the_verified_count()
    {
        Finding finding = FindingWith("agent-draft");
        finding.AgentExecutionTraceId = "trace-1";
        FindingVerifierRecord verifier = FindingVerifierKindResolver.Resolve(finding);

        VerificationIndependenceSummary summary =
            VerificationIndependenceSummaryCalculator.Calculate([finding], [verifier]);

        summary.VerificationPassExists.Should().BeTrue();
        summary.TotalDecisionGradeFindings.Should().Be(1);
        summary.IndependentlyVerifiedCount.Should().Be(0);
        summary.ModelOnlyCount.Should().Be(1);
        summary.EvidenceBasis.Should().Contain("0 of 1");
        summary.EvidenceBasis.Should().NotContain("%");
    }

    [Fact]
    public void Markdown_export_includes_origin_verifier_scope_and_basis()
    {
        Finding finding = SealedCandidate();
        DecisionGradeVerificationExportSection section =
            DecisionGradeVerificationExportSectionBuilder.Build([finding]);
        FindingVerificationReportDocumentModel model = CreateReportModel(section);

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);

        markdown.Should().Contain("## Decision-grade verification");
        markdown.Should().Contain("Deterministic rule");
        markdown.Should().Contain("resource:storage-1");
        markdown.Should().Contain("1 of 1");
        markdown.Should().NotContain("%");

        byte[] docx = FindingVerificationReportDocxRenderer.Render(model);
        using MemoryStream stream = new(docx);
        using WordprocessingDocument document = WordprocessingDocument.Open(stream, false);
        string docxText = document.MainDocumentPart!.Document.Body!.InnerText;
        docxText.Should().Contain("Decision-grade verification");
        docxText.Should().Contain("Deterministic rule");
        docxText.Should().Contain("1 of 1");
    }

    [Fact]
    public void Critical_finding_without_evidence_remains_held_in_markdown_and_docx()
    {
        Finding missing = SealedCandidate();
        missing.FindingId = "critical-no-refs";
        missing.EvidenceRefs.Clear();
        Finding supported = SealedCandidate();
        supported.FindingId = "critical-with-refs";
        FindingVerificationReportDocumentModel model = CreateReportModel(
            DecisionGradeVerificationExportSectionBuilder.Build([missing, supported]));

        string markdown = FindingVerificationReportMarkdownRenderer.Render(model);
        using MemoryStream stream = new(FindingVerificationReportDocxRenderer.Render(model));
        using WordprocessingDocument docx = WordprocessingDocument.Open(stream, false);
        var paragraphs = docx.MainDocumentPart!.Document.Body!
            .Descendants<DocumentFormat.OpenXml.Wordprocessing.Paragraph>().Select(paragraph => paragraph.InnerText);

        foreach (IEnumerable<string> format in new[] { markdown.Split('\n').AsEnumerable(), paragraphs })
        {
            string held = format.Single(line => line.Contains("critical-no-refs:", StringComparison.Ordinal));
            held.Should().Contain("support refs 0");
            held.Should().Contain("seal held: High-severity finding has no evidence scope.");
            held.Should().NotContain("seal in lane");
            format.Single(line => line.Contains("critical-with-refs:", StringComparison.Ordinal))
                .Should().Contain("seal in lane");
        }
    }

    private static FindingVerificationReportDocumentModel CreateReportModel(DecisionGradeVerificationExportSection section) =>
        new()
        {
            ReportId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            RunId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            SourceManifestHash = "sha256-sealed",
            ReportHash = "sha256-report",
            CreatedUtc = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc),
            Summary = new FindingVerificationReportConfirmedRateSummary
            {
                TotalResults = 0,
                MaterializedCount = 0,
                MitigatedCount = 0,
                NotObservedCount = 0,
                NotVerifiableCount = 0,
                VerifiableDenominator = 0,
                ConfirmedNumerator = 0,
                ConfirmedRate = null,
            },
            Findings = [],
            DecisionGradeVerification = section,
        };

    private static DecisionGradeSealDecision Decide(Finding finding)
    {
        FindingVerifierRecord verifier = FindingVerifierKindResolver.Resolve(finding);
        FindingEvidenceScopeStatement scope = FindingEvidenceScopeResolver.Resolve(finding);
        AdversarialFalsificationResult falsification = AdversarialFalsificationExecutor.Execute(finding);

        return DecisionGradeSealGate.Decide(finding, verifier, scope, falsification);
    }

    private static Finding SealedCandidate()
    {
        Finding finding = FindingWith("policy-pack");
        finding.Severity = FindingSeverity.Critical;
        finding.EvidenceRefs.Add("resource:storage-1");
        finding.Properties[FindingPropertyKeys.FalsificationDisposition] = "Survived";

        return finding;
    }

    private static Finding FindingWith(string engineType) =>
        new()
        {
            FindingId = "finding-1",
            EngineType = engineType,
            Severity = FindingSeverity.Info,
            Title = "Sample",
        };
}
