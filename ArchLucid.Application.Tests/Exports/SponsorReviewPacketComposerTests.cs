using ArchLucid.Application.Bootstrap;
using ArchLucid.Application.Exports;
using ArchLucid.Application.Exports.ArchitectureReviewBoard;
using ArchLucid.Application.Pilots;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Contracts.Exports;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Roi;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Exports;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SponsorReviewPacketComposerTests
{
    [Fact]
    public void Sponsor_trace_only_links_a_supporting_finding_in_the_same_stored_review()
    {
        Guid review = Guid.Parse("9aa4b1aa-9942-46a4-a8f0-098ec0c78006");
        FindingsSnapshot stored = new()
        {
            RunId = review,
            Findings = [new Finding { FindingId = "sealed-finding-1" }],
        };

        SponsorReviewPacketBuilder.ResolveFindingInspectHref(review, ["other", "sealed-finding-1"], stored).Should().Be(
            "/architecture/reviews/9aa4b1aa-9942-46a4-a8f0-098ec0c78006/findings/sealed-finding-1/evidence-trace");
        SponsorReviewPacketBuilder.ResolveFindingInspectHref(review, ["invented"], stored).Should().BeEmpty();
        SponsorReviewPacketBuilder.ResolveFindingInspectHref(Guid.NewGuid(), ["sealed-finding-1"], stored).Should().BeEmpty();
        stored.CoverageOutputUnavailable = true;
        SponsorReviewPacketBuilder.ResolveFindingInspectHref(review, ["sealed-finding-1"], stored).Should().BeEmpty();
    }

    [Fact]
    public void ComposeMarkdown_marks_demo_run_evidence_badges_demo_derived()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = ContosoRetailDemoIdentifiers.RunBaseline,
                RequestId = ContosoRetailDemoIdentifiers.RequestContoso,
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1"
            },
            Manifest = new GoldenManifest
            {
                RunId = ContosoRetailDemoIdentifiers.RunBaseline,
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow }
            }
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            ["Finding one"],
            roiSummary,
            DateTime.UtcNow);

        markdown.Should().Contain("demo-derived");
        markdown.Should().Contain("HOLD posture");
    }

    [Fact]
    public void ComposeMarkdown_includes_top_level_demo_notice_for_demo_run()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = ContosoRetailDemoIdentifiers.RunBaseline,
                RequestId = ContosoRetailDemoIdentifiers.RequestContoso,
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1"
            },
            Manifest = new GoldenManifest
            {
                RunId = ContosoRetailDemoIdentifiers.RunBaseline,
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow }
            }
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            ["Finding one"],
            roiSummary,
            DateTime.UtcNow);

        int demoNoticeIndex = markdown.IndexOf("Demo notice", StringComparison.Ordinal);
        int manifestSummaryIndex = markdown.IndexOf("## Manifest summary", StringComparison.Ordinal);

        demoNoticeIndex.Should().BeGreaterThan(-1);
        manifestSummaryIndex.Should().BeGreaterThan(-1);
        demoNoticeIndex.Should().BeLessThan(manifestSummaryIndex);
        markdown.Should().Contain(ArchitectureReviewBoardCoverPageContent.DemoTenantNotice);
    }

    [Fact]
    public void ComposeMarkdown_includes_active_trial_notice_when_provided()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1"
            },
            Manifest = new GoldenManifest
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow }
            }
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            ["Finding one"],
            roiSummary,
            DateTime.UtcNow,
            activeTrialExportNotice: ActiveTrialExportNoticeFormatter.BaseSuffix);

        markdown.Should().Contain("Trial notice");
        markdown.Should().Contain(ActiveTrialExportNoticeFormatter.BaseSuffix);
    }

    [Fact]
    public void ComposeMarkdown_prepends_sendable_export_cover_when_honesty_material_present()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1"
            },
            Manifest = new GoldenManifest
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow }
            }
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh
        };

        CareerExportCoverageHonestyInput careerExportHonesty = new(
            new SponsorReviewCoverageHonestyContext(
                RunId: detail.Run!.RunId,
                Verdict: new FeasibilityVerdict { Kind = FeasibilityVerdictKind.SoftInfeasible, Summary = "Blocked" },
                AnalysisStagesComplete: true,
                ActorNodeCount: 1),
            EnginesSucceeded: 4,
            WorkingDesk: true,
            ClassificationCounts: null,
            CatalogAdvisoryEngineFailureCount: 0,
            PreCommitGateEnabled: true,
            StructuralExecutionMode: StructuralExecutionMode.Simulator,
            IsSampleRun: false,
            RuleSetId: "azure-waf",
            RuleSetVersion: "2024.1");

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            ["Finding one"],
            roiSummary,
            DateTime.UtcNow,
            careerExportHonesty: careerExportHonesty);

        markdown.Should().Contain("## Sendable export cover");
        markdown.Should().Contain("Policy pack: azure-waf @ 2024.1");
        markdown.Should().Contain("## Measurement floor");
    }

    [Fact]
    public void ComposeMarkdown_uses_omission_copy_for_missing_manifest_summary_values()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun { RunId = string.Empty },
            Manifest = new GoldenManifest
            {
                RunId = "manifest-1",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                // Empty version (not ManifestMetadata's default "v1") so the composer emits omission copy without CS8625.
                Metadata = new ManifestMetadata { ManifestVersion = string.Empty },
            },
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh,
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow);

        markdown.Should().Contain("Manifest version was not stored.");
        markdown.Should().Contain("Review ID was not stored.");
        markdown.Should().Contain("- **Status:** Created");
    }

    [Fact]
    public void ComposeMarkdown_maps_committed_run_status_to_finalized_in_manifest_summary()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "cccccccccccccccccccccccccccccccc",
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1",
            },
            Manifest = new GoldenManifest
            {
                RunId = "cccccccccccccccccccccccccccccccc",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow },
            },
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh,
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow);

        markdown.Should().Contain("- **Status:** Finalized");
        markdown.Should().NotContain("- **Status:** Committed");
    }

    [Fact]
    public void ComposeMarkdown_labels_null_manifest_and_roi_sections()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Status = ArchitectureRunStatus.Committed,
            },
            Manifest = null,
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh,
            BasisBreakdown = null,
            RealizedValue = null,
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow);

        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.ManifestNotStored);
        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.RoiBasisBreakdownNotStored);
        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.RealizedValueNotStored);
        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.ProofPackageNotLoaded);
    }

    [Fact]
    public void ComposeMarkdown_decision_rows_distinguish_empty_from_null_fields()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1",
            },
            Manifest = new GoldenManifest
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow },
            },
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh,
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow,
            topDecisions:
            [
                new SponsorReviewPacketDecisionRow
                {
                    Title = string.Empty,
                    SelectedOption = string.Empty,
                },
            ]);

        markdown.Should().Contain($"**{SponsorReviewPacketExportHonestyCopy.DecisionTitleStoredEmpty}**");
        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.SelectedOptionStoredEmpty);
    }

    [Fact]
    public void ComposeMarkdown_top_decisions_use_not_stored_copy_for_blank_rows()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1",
            },
            Manifest = new GoldenManifest
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow },
            },
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh,
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow,
            topDecisions:
            [
                new SponsorReviewPacketDecisionRow
                {
                    Title = " ",
                    SelectedOption = string.Empty,
                },
            ]);

        markdown.Should().Contain(
            $"**Decision title was not stored.** — {SponsorReviewPacketExportHonestyCopy.SelectedOptionStoredEmpty}");
    }

    [Fact]
    public void ComposeMarkdown_always_includes_top_decisions_section_when_empty()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1",
            },
            Manifest = new GoldenManifest
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow },
            },
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = string.Empty,
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow,
            topDecisions: []);

        markdown.Should().Contain("## First five decisions (not ranked)");
        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.TopDecisionsNotStored);
        markdown.Should().Contain($"**Pricing basis note:** {SponsorReviewPacketExportHonestyCopy.PricingBasisNoteNotStored}");
        markdown.Should().Contain($"**Cost evidence freshness:** {SponsorReviewPacketExportHonestyCopy.CostEvidenceFreshnessNotStored}");
        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.TenantPricingDefaultsNotStored);
    }

    [Fact]
    public void ComposeMarkdown_portfolio_signals_include_workspace_snapshot_disclaimer_and_derived_empty_next_actions()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                Status = ArchitectureRunStatus.Committed,
                CurrentManifestVersion = "v1",
            },
            Manifest = new GoldenManifest
            {
                RunId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow },
            },
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
            CostEvidenceFreshnessStatus = RoiCostEvidenceFreshness.Fresh,
        };

        SponsorReviewPacketPortfolioSignals portfolioSignals = new()
        {
            NextActions = [],
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow,
            portfolioSignals: portfolioSignals);

        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.PortfolioSignalsWorkspaceSnapshotDisclaimer);
        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.PortfolioNextActionsDerivedEmpty);
    }

    [Fact]
    public void ComposeMarkdown_top_decisions_non_guid_review_id_uses_register_honesty_copy()
    {
        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = "not-a-guid",
                Status = ArchitectureRunStatus.Committed,
            },
            Manifest = new GoldenManifest
            {
                RunId = "not-a-guid",
                SystemName = "Contoso",
                Services = [],
                Datastores = [],
                Relationships = [],
                Governance = new ManifestGovernance(),
                Metadata = new ManifestMetadata { ManifestVersion = "v1", CreatedUtc = DateTime.UtcNow },
            },
        };

        SponsorRoiSummaryResponse roiSummary = new()
        {
            SavingsPricingBasis = SponsorRoiSavingsPricingBasis.Retail,
        };

        string markdown = SponsorReviewPacketComposer.ComposeMarkdown(
            detail,
            "Sponsor report prose.",
            [],
            roiSummary,
            DateTime.UtcNow,
            topDecisions: [],
            topDecisionsReviewIdNotGuid: true);

        markdown.Should().Contain(SponsorReviewPacketExportHonestyCopy.DecisionRegisterReviewIdNotGuid);
    }
}
