"use client";

import Link from "next/link";
import { ChevronDown } from "lucide-react";
import { useCallback, useEffect, useMemo, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { StatusTag } from "@/components/StatusTag";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import {
  TROUBLESHOOTING_ISSUE_KIND_LABELS,
  troubleshootingCommonIssues,
  type TroubleshootingIssue,
} from "@/lib/troubleshooting-help-guide-content";
import {
  filterTroubleshootingIssues,
  groupTroubleshootingIssuesByKind,
} from "@/lib/troubleshooting-common-issues-triage";
import { resolveTroubleshootingIssueKindStatus } from "@/lib/troubleshooting-issue-kind-status";
import {
  helpTroubleshootingSearchHrefFromSearch,
  parseHelpTroubleshootingSearchQuery,
} from "@/lib/help/help-troubleshooting-search-url";
import {
  helpTroubleshootingIssueDisclosureHrefFromSearch,
  parseHelpTroubleshootingIssueFromSearch,
} from "@/lib/help/help-troubleshooting-issue-disclosure-url";
import {
  OPERATOR_SHELL_SCROLL_OFFSET_CLASS,
  OPERATOR_TYPOGRAPHY,
} from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

function TroubleshootingIssueCard(props: {
  readonly issue: TroubleshootingIssue;
  readonly open: boolean;
  readonly onOpenChange: (issueId: string | null) => void;
}): React.ReactElement {
  const { issue } = props;
  const kindStatus = resolveTroubleshootingIssueKindStatus(issue.kind);

  return (
    <details
      id={issue.id}
      className={cn(
        "group rounded-lg border border-neutral-200 bg-white px-4 py-3 shadow-sm open:shadow-md dark:border-neutral-800 dark:bg-neutral-950",
        OPERATOR_SHELL_SCROLL_OFFSET_CLASS,
      )}
      data-testid={`troubleshooting-issue-${issue.id}`}
      open={props.open}
    >
      <summary
        onClick={(event) => {
          event.preventDefault();
          props.onOpenChange(props.open ? null : issue.id);
        }}
        onKeyDown={(event) => {
          // Since we prevent the native <summary> toggle behavior on click,
          // explicitly support keyboard activation (Space/Enter) as well.
          if (event.key === "Enter" || event.key === " ") {
            event.preventDefault();
            props.onOpenChange(props.open ? null : issue.id);
          }
        }}
        className={cn(
          "flex cursor-pointer list-none flex-wrap items-center gap-2 rounded-md px-1 py-1 marker:content-none hover:bg-neutral-50 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--al-accent-border-focus)] dark:hover:bg-neutral-900 [&::-webkit-details-marker]:hidden",
          OPERATOR_TYPOGRAPHY.cardTitle,
        )}
      >
        <ChevronDown
          className="h-4 w-4 shrink-0 text-neutral-500 transition-transform group-open:rotate-180 dark:text-neutral-400"
          aria-hidden
        />
        <span className="font-medium text-al-text-primary">{issue.title}</span>
        <StatusTag kind={kindStatus.kind} label={kindStatus.label} />
      </summary>
      <dl className={cn("m-0 mt-3 space-y-3", OPERATOR_TYPOGRAPHY.body)}>
        <div>
          <dt className="font-medium text-al-text-primary">What you see</dt>
          <dd className="m-0 mt-1 text-al-text-secondary">{issue.whatYouSee}</dd>
        </div>
        <div>
          <dt className="font-medium text-al-text-primary">Likely cause</dt>
          <dd className="m-0 mt-1 text-al-text-secondary">{issue.likelyCause}</dd>
        </div>
        <div>
          <dt className="font-medium text-al-text-primary">Try first</dt>
          <dd className="m-0 mt-1 text-al-text-secondary">{issue.tryFirst}</dd>
        </div>
        <div>
          <dt className="font-medium text-al-text-primary">If still blocked</dt>
          <dd className="m-0 mt-1 text-al-text-secondary">{issue.ifStillBlocked}</dd>
        </div>
      </dl>
      <div className={cn("mt-4 flex flex-wrap gap-2", OPERATOR_TYPOGRAPHY.body)}>
        {issue.nextSteps.map((step) => (
          <Button key={`${issue.id}-${step.href}`} asChild size="sm" variant="outline">
            <Link href={step.href}>{step.label}</Link>
          </Button>
        ))}
      </div>
    </details>
  );
}

/** Filterable, owner-grouped Common issues list for `/help/troubleshooting`. */
export function TroubleshootingCommonIssuesList(): React.ReactElement {
  const { productLine } = useProductLine();
  const commonIssues = useMemo(() => troubleshootingCommonIssues(productLine), [productLine]);
  const router = useRouter();
  const pathname = usePathname() ?? "/help/troubleshooting";
  const searchParams = useSearchParams();
  const currentSearch = searchParams.toString();
  const urlQuery = parseHelpTroubleshootingSearchQuery(searchParams.get("q"));
  const helpTroubleshootingIssueParam = searchParams.get("helpTroubleshootingIssue");
  const [query, setQuery] = useState(urlQuery);
  const [openIssueId, setOpenIssueIdState] = useState(() =>
    parseHelpTroubleshootingIssueFromSearch(helpTroubleshootingIssueParam),
  );

  const syncOpenIssueToUrl = useCallback(
    (issueId: string | null) => {
      router.replace(helpTroubleshootingIssueDisclosureHrefFromSearch(searchParams.toString(), issueId, pathname), {
        scroll: false,
      });
    },
    [pathname, router, searchParams],
  );

  const setOpenIssueId = useCallback(
    (issueId: string | null) => {
      setOpenIssueIdState(issueId ?? "");
      syncOpenIssueToUrl(issueId);
    },
    [syncOpenIssueToUrl],
  );

  useEffect(() => {
    setOpenIssueIdState(parseHelpTroubleshootingIssueFromSearch(helpTroubleshootingIssueParam));
  }, [helpTroubleshootingIssueParam]);

  useEffect(() => {
    setQuery(urlQuery);
  }, [urlQuery]);

  useEffect(() => {
    const handle = window.setTimeout(() => {
      const nextHref = helpTroubleshootingSearchHrefFromSearch(searchParams.toString(), query);

      if (`${window.location.pathname}${window.location.search}` !== nextHref) {
        router.replace(nextHref, { scroll: false });
      }
    }, 250);

    return () => {
      window.clearTimeout(handle);
    };
  }, [query, router, searchParams]);

  const filtered = useMemo(
    () => filterTroubleshootingIssues(commonIssues, query),
    [commonIssues, query],
  );
  const groups = useMemo(() => groupTroubleshootingIssuesByKind(filtered), [filtered]);

  return (
    <div className="space-y-3" data-testid="troubleshooting-common-issues-list">
      <div className="space-y-1">
        <label
          htmlFor="troubleshooting-issue-filter"
          className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.helper)}
        >
          Filter symptoms
        </label>
        <Input
          id="troubleshooting-issue-filter"
          type="search"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
          placeholder="e.g. sign in, export, findings"
          data-testid="troubleshooting-issue-filter"
          className="max-w-md"
        />
      </div>

      {groups.length === 0 ? (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)} data-testid="troubleshooting-issues-empty">
          No symptoms match that filter. Clear the filter or try a shorter phrase.
        </p>
      ) : (
        groups.map((group) => (
          <div key={group.kind} className="space-y-2" data-testid={`troubleshooting-issue-group-${group.kind}`}>
            <h3 className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
              {TROUBLESHOOTING_ISSUE_KIND_LABELS[group.kind]}
            </h3>
            <div className="space-y-3">
              {group.issues.map((issue) => (
                <TroubleshootingIssueCard
                  key={issue.id}
                  issue={issue}
                  open={openIssueId === issue.id}
                  onOpenChange={setOpenIssueId}
                />
              ))}
            </div>
          </div>
        ))
      )}
    </div>
  );
}
