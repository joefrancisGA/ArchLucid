"use client";

import { cn } from "@/lib/utils";
import { useCallback, useEffect, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { Button } from "@/components/ui/button";
import { ItsmOutboundCareerHonestyStrip } from "@/components/itsm/ItsmOutboundCareerHonestyStrip";
import { ItsmOutboundTriadClarityStrip } from "@/components/itsm/ItsmOutboundTriadClarityStrip";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  createItsmOutboundIssue,
  listItsmFindingCorrelations,
  type ItsmFindingCorrelationListItem,
} from "@/lib/api/itsm-outbound-api";
import {
  ITSM_TICKET_LINKAGE_CREATE_INTRO,
  ITSM_TICKET_LINKAGE_DUPLICATE_BLOCKED,
} from "@/lib/vocabulary/finding-correlation-vocabulary";
import { OPERATOR_BODY_INLINE_LINK_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { useItsmNativeCreateEnabled } from "@/lib/use-itsm-native-create-enabled";
import { showSuccess } from "@/lib/toast";
import {
  itsmOutboundCreateIssuePanelsHrefFromSearch,
  parseItsmOutboundCreateFindingIdFromSearch,
  parseItsmOutboundCreateOpenFromSearch,
} from "@/lib/itsm/itsm-outbound-create-issue-panels-url";
import { formatSecureNowItsmDraftContextLine } from "@/lib/product-line/securenow-stop-itsm-handoff";
import { ITSM_OUTBOUND_CREATE_SUBMIT_DISCIPLINE_LINE } from "@/lib/itsm/itsm-outbound-create-submit-honesty-copy";

export type ItsmOutboundProvider = "Jira" | "ServiceNow" | "Azure Boards";

export type ItsmOutboundCreateIssueDialogProps = {
  readonly findingId: string;
  readonly scopedRunId?: string;
  readonly prominent?: boolean;
};

function isProviderLinked(
  correlations: readonly ItsmFindingCorrelationListItem[],
  provider: ItsmOutboundProvider,
): boolean {
  return correlations.some((correlation) => correlation.provider === provider);
}

/** Finding detail CTA: create a linked Jira issue or ServiceNow incident when native ITSM is enabled. */
export function ItsmOutboundCreateIssueDialog(props: ItsmOutboundCreateIssueDialogProps): React.JSX.Element | null {
  return <FindingItsmOutboundCreateIssueDialog key={props.findingId} {...props} />;
}

function FindingItsmOutboundCreateIssueDialog({
  findingId,
  scopedRunId,
  prominent = false,
}: ItsmOutboundCreateIssueDialogProps): React.JSX.Element | null {
  const nativeCreateEnabled = useItsmNativeCreateEnabled();
  const router = useRouter();
  const pathname = usePathname() ?? "";
  const searchParams = useSearchParams();
  const itsmCreateOpenParam = searchParams.get("itsmCreateOpen");
  const itsmCreateFindingIdParam = searchParams.get("itsmCreateFindingId");
  const [open, setOpenState] = useState(() =>
    parseItsmOutboundCreateOpenFromSearch(itsmCreateOpenParam)
      && parseItsmOutboundCreateFindingIdFromSearch(itsmCreateFindingIdParam) === findingId,
  );
  const [provider, setProvider] = useState<ItsmOutboundProvider>("Jira");
  const [correlations, setCorrelations] = useState<ItsmFindingCorrelationListItem[]>([]);
  const [correlationsLoaded, setCorrelationsLoaded] = useState(false);
  const [busy, setBusy] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const mountedRef = useRef(false);

  useEffect(() => {
    mountedRef.current = true;
    return () => {
      mountedRef.current = false;
    };
  }, []);

  const syncItsmCreateToUrl = useCallback(
    (nextOpen: boolean) => {
      if (pathname.length === 0) {
        return;
      }

      router.replace(
        itsmOutboundCreateIssuePanelsHrefFromSearch(
          searchParams.toString(),
          nextOpen ? { open: true, findingId } : { open: false, findingId: null },
          pathname,
        ),
        { scroll: false },
      );
    },
    [findingId, pathname, router, searchParams],
  );

  const setOpen = useCallback(
    (next: boolean) => {
      setOpenState(next);
      syncItsmCreateToUrl(next);
    },
    [syncItsmCreateToUrl],
  );

  useEffect(() => {
    const urlOpen = parseItsmOutboundCreateOpenFromSearch(itsmCreateOpenParam);
    const urlFindingId = parseItsmOutboundCreateFindingIdFromSearch(itsmCreateFindingIdParam);

    if (!urlOpen || urlFindingId !== findingId) {
      setOpenState(false);

      return;
    }

    setOpenState(true);
  }, [findingId, itsmCreateFindingIdParam, itsmCreateOpenParam]);

  const reloadCorrelations = useCallback(async (): Promise<void> => {
    const body = await listItsmFindingCorrelations(findingId);
    if (mountedRef.current) {
      setCorrelations(body.correlations ?? []);
      setCorrelationsLoaded(true);
    }
  }, [findingId]);

  useEffect(() => {
    if (!nativeCreateEnabled) {
      return undefined;
    }

    let canceled = false;

    void (async () => {
      try {
        await reloadCorrelations();
      } catch {
        if (!canceled) {
          setCorrelationsLoaded(true);
        }
      }
    })();

    return () => {
      canceled = true;
    };
  }, [findingId, nativeCreateEnabled, reloadCorrelations]);

  useEffect(() => {
    if (!open) {
      return;
    }

    setErrorMessage(null);

    if (!isProviderLinked(correlations, "Jira")) {
      setProvider("Jira");
    } else if (!isProviderLinked(correlations, "Azure Boards")) {
      setProvider("Azure Boards");
    } else if (!isProviderLinked(correlations, "ServiceNow")) {
      setProvider("ServiceNow");
    }
  }, [correlations, open]);

  if (!nativeCreateEnabled) {
    return null;
  }

  const jiraLinked = isProviderLinked(correlations, "Jira");
  const azureBoardsLinked = isProviderLinked(correlations, "Azure Boards");
  const serviceNowLinked = isProviderLinked(correlations, "ServiceNow");
  const selectedProviderLinked = isProviderLinked(correlations, provider);
  const allProvidersLinked = jiraLinked && azureBoardsLinked && serviceNowLinked;

  async function onCreateIssue(): Promise<void> {
    if (selectedProviderLinked) {
      return;
    }

    setBusy(true);
    setErrorMessage(null);

    try {
      const created = await createItsmOutboundIssue(findingId, provider);
      if (!mountedRef.current) {
        return;
      }

      showSuccess(`${created.provider} issue created: ${created.externalKey ?? "linked"}`);

      try {
        await reloadCorrelations();
      } catch {
        if (!mountedRef.current) {
          return;
        }

        // The create response already confirms that this provider was linked.
        setCorrelations((current) => [
          ...current.filter((correlation) => correlation.provider !== provider),
          { provider, externalKey: created.externalKey ?? undefined },
        ]);
        setCorrelationsLoaded(true);
      }

      if (mountedRef.current) {
        setOpen(false);
      }
    } catch (error) {
      if (mountedRef.current) {
        const message = error instanceof Error ? error.message : "ITSM create failed.";
        setErrorMessage(message);
      }
    } finally {
      if (mountedRef.current) {
        setBusy(false);
      }
    }
  }

  return (
    <>
      <Button
        type="button"
        variant={prominent ? "default" : "outline"}
        size={prominent ? "default" : "sm"}
        disabled={correlationsLoaded && allProvidersLinked}
        onClick={() => {
          setOpen(true);
        }}
        data-testid="itsm-create-issue-open"
      >
        Create issue
      </Button>

      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="sm:max-w-md" data-testid="itsm-create-issue-dialog">
          <DialogHeader>
            <DialogTitle>Create linked work item</DialogTitle>
            <DialogDescription>
              {ITSM_TICKET_LINKAGE_CREATE_INTRO} {ITSM_TICKET_LINKAGE_DUPLICATE_BLOCKED}
            </DialogDescription>
          </DialogHeader>

          <ItsmOutboundTriadClarityStrip className="mb-0" />
          <ItsmOutboundCareerHonestyStrip scopedRunId={scopedRunId} className="mb-0" />
          <p
            className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="itsm-create-issue-draft-context"
          >
            {formatSecureNowItsmDraftContextLine({ findingId, providerLabel: provider })}
          </p>

          <div className="space-y-4">
            <div className="space-y-2">
              <Label htmlFor="itsm-create-provider">Provider</Label>
              <Select
                value={provider}
                onValueChange={(value) => {
                  setProvider(value as ItsmOutboundProvider);
                  setErrorMessage(null);
                }}
              >
                <SelectTrigger id="itsm-create-provider" data-testid="itsm-create-provider-select">
                  <SelectValue placeholder="Select provider" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="Jira" disabled={jiraLinked}>
                    Jira{jiraLinked ? " (already linked)" : ""}
                  </SelectItem>
                  <SelectItem value="Azure Boards" disabled={azureBoardsLinked}>
                    Azure Boards{azureBoardsLinked ? " (already linked)" : ""}
                  </SelectItem>
                  <SelectItem value="ServiceNow" disabled={serviceNowLinked}>
                    ServiceNow{serviceNowLinked ? " (already linked)" : ""}
                  </SelectItem>
                </SelectContent>
              </Select>
            </div>

            {correlations.length > 0 ? (
              <ul className={cn("space-y-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {correlations.map((correlation) => (
                  <li key={`${correlation.provider}-${correlation.externalKey}`}>
                    <span className="font-medium text-al-text-primary">{correlation.provider}</span> ·{" "}
                    <code>{correlation.externalKey}</code>
                    {correlation.externalUrl ? (
                      <>
                        {" "}
                        ·{" "}
                        <a
                          href={correlation.externalUrl}
                          target="_blank"
                          rel="noreferrer"
                          className={OPERATOR_BODY_INLINE_LINK_CLASS}
                        >
                          Open
                        </a>
                      </>
                    ) : null}
                  </li>
                ))}
              </ul>
            ) : null}

            {errorMessage ? (
              <p className={cn("m-0 text-red-600 dark:text-red-400", OPERATOR_TYPOGRAPHY.body)} role="alert">
                {errorMessage}
              </p>
            ) : null}
          </div>

          <p
            className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="itsm-create-issue-submit-discipline"
          >
            {ITSM_OUTBOUND_CREATE_SUBMIT_DISCIPLINE_LINE}
          </p>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              disabled={busy}
              onClick={() => {
                setOpen(false);
              }}
            >
              Cancel
            </Button>
            <Button
              type="button"
              variant="primary"
              disabled={busy || selectedProviderLinked}
              onClick={() => {
                void onCreateIssue();
              }}
              data-testid="itsm-create-issue-submit"
            >
              {busy ? "Creating…" : provider === "Azure Boards" ? "Create work item" : "Create issue"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
