"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { Card, CardContent } from "@/components/ui/card";
import { GOVERNANCE_STANDARDS_AND_RULES_PATH } from "@/lib/governance/governance-route-paths";
import {
  standardsRulesEvidenceCoverageHrefFromSearch,
  standardsRulesLinkedFindingsHrefFromSearch,
  standardsRulesResetFiltersHrefFromSearch,
} from "@/lib/governance/standards-rules-filters-url";
import {
  STANDARDS_RULES_SUMMARY_EVIDENCE_COVERAGE_LABEL,
  STANDARDS_RULES_SUMMARY_FRAMEWORKS_LABEL,
  STANDARDS_RULES_SUMMARY_LINKED_FINDINGS_LABEL,
} from "@/lib/standards-rules-page";
import type { StandardsRulesSummary } from "@/lib/standards-rules-rows";
import { OPERATOR_KPI_CARD_TITLE, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type StandardsRulesSummaryStripProps = {
  readonly summary: StandardsRulesSummary;
};

function SummaryMetricCard(props: {
  readonly label: string;
  readonly value: string;
  readonly testId: string;
  readonly onClick?: () => void;
  readonly pressed?: boolean;
  readonly actionHint?: string;
}) {
  const interactive = props.onClick !== undefined;

  return (
    <Card
      data-testid={props.testId}
      className={cn(
        interactive &&
          "cursor-pointer transition hover:border-[var(--al-accent-interactive)] focus-within:ring-2 focus-within:ring-[var(--al-accent-interactive)]",
        props.pressed === true && "border-[var(--al-accent-interactive)]",
      )}
    >
      <CardContent className="px-4 py-3">
        {interactive ? (
          <button
            type="button"
            className="m-0 w-full border-0 bg-transparent p-0 text-left"
            aria-pressed={props.pressed === true}
            onClick={props.onClick}
          >
            <p className={cn("m-0", OPERATOR_KPI_CARD_TITLE)}>{props.label}</p>
            <p className={cn("m-0 mt-1 tabular-nums text-al-text-primary", OPERATOR_TYPOGRAPHY.kpiValue)}>{props.value}</p>
            <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
              {props.actionHint ?? "this workspace"}
            </p>
          </button>
        ) : (
          <>
            <p className={cn("m-0", OPERATOR_KPI_CARD_TITLE)}>{props.label}</p>
            <p className={cn("m-0 mt-1 tabular-nums text-al-text-primary", OPERATOR_TYPOGRAPHY.kpiValue)}>{props.value}</p>
            <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
              {props.actionHint ?? "this workspace"}
            </p>
          </>
        )}
      </CardContent>
    </Card>
  );
}

export function StandardsRulesSummaryStrip(props: StandardsRulesSummaryStripProps) {
  const { summary } = props;
  const router = useRouter();
  const pathname = usePathname() ?? GOVERNANCE_STANDARDS_AND_RULES_PATH;
  const searchParams = useSearchParams();
  const currentSearch = searchParams.toString();

  const navigateFilter = (href: string): void => {
    router.replace(href, { scroll: false });
  };

  return (
    <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-4" data-testid="standards-rules-summary-strip">
      <SummaryMetricCard
        testId="standards-rules-summary-standards"
        value={String(summary.standardsInScope)}
        label={STANDARDS_RULES_SUMMARY_FRAMEWORKS_LABEL}
        onClick={() => {
          navigateFilter(standardsRulesResetFiltersHrefFromSearch(currentSearch, pathname));
        }}
      />
      <SummaryMetricCard
        testId="standards-rules-summary-rules"
        value={String(summary.rulesEnforced)}
        label="Rules enforced"
        onClick={() => {
          navigateFilter(standardsRulesResetFiltersHrefFromSearch(currentSearch, pathname));
        }}
      />
      <SummaryMetricCard
        testId="standards-rules-summary-findings"
        value={String(summary.rulesWithLinkedFindings)}
        label={STANDARDS_RULES_SUMMARY_LINKED_FINDINGS_LABEL}
        onClick={() => {
          navigateFilter(standardsRulesLinkedFindingsHrefFromSearch(currentSearch, "linked", pathname));
        }}
      />
      <SummaryMetricCard
        testId="standards-rules-summary-evidence"
        value={`${summary.evidencedRules}/${summary.rulesEnforced} (${summary.evidenceCoverageLabel})`}
        label={STANDARDS_RULES_SUMMARY_EVIDENCE_COVERAGE_LABEL}
        actionHint="Click to show rules without evidence"
        onClick={() => {
          navigateFilter(standardsRulesEvidenceCoverageHrefFromSearch(currentSearch, "unevidenced", pathname));
        }}
      />
    </div>
  );
}