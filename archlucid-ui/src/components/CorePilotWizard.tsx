"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_BODY_INLINE_LINK_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import Link from "next/link";
import type { ReactNode } from "react";
import { useCallback, useEffect, useReducer, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { GlossaryTooltip } from "@/components/GlossaryTooltip";
import { InAppHelpLink } from "@/components/InAppHelpLink";
import { BUYER_ONBOARDING_PAGE_TITLE } from "@/lib/buyer/buyer-polish-copy";
import { FIRST_ARCHITECTURE_REVIEW_PAGE_TITLE } from "@/lib/first-architecture-review-help-copy";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogDescription,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Progress } from "@/components/ui/progress";
import {
  CORE_PILOT_WIZARD_OPEN_EVENT,
  CORE_PILOT_WIZARD_STEP_COUNT,
  CORE_PILOT_WIZARD_STORAGE_KEY,
  corePilotWizardReducer,
  createInitialCorePilotWizardState,
  parseStoredCorePilotWizardState,
  stringifyCorePilotWizardState,
} from "@/lib/core-pilot-wizard-state";
import {
  corePilotWizardHrefFromSearch,
  parseCorePilotWizardOpenFromSearch,
  parseCorePilotWizardStepFromSearch,
} from "@/lib/operator/core-pilot-wizard-url";

type WizardBlueprintStep = {
  id: string;
  title: string;
  body: ReactNode;
};

const BLUEPRINT_STEPS: WizardBlueprintStep[] = [
  {
    id: "welcome",
    title: "Welcome — your first architecture review",
    body: (
      <p className="m-0 leading-relaxed text-neutral-700 dark:text-neutral-200">
        This short guide follows the first architecture review path: readiness → structured request → assessment → finalize → review outputs. Close anytime; your place is saved in this browser.
      </p>
    ),
  },
  {
    id: "configure",
    title: "Connect storage, database, and authentication",
    body: (
      <div className="space-y-2 leading-relaxed text-neutral-700 dark:text-neutral-200">
        <p className="m-0">
          Stand up Sql + credential wiring for your <GlossaryTooltip termKey="scope">scope</GlossaryTooltip> (see PILOT_GUIDE). When unsure, anchor on tenant isolation expectations and documented
          private endpoints.
        </p>
        <p className="m-0">
          <Link
            href="/architecture/first-review-guide"
            className={OPERATOR_BODY_INLINE_LINK_CLASS}
          >
            Open {BUYER_ONBOARDING_PAGE_TITLE} →
          </Link>
        </p>
      </div>
    ),
  },
  {
    id: "health",
    title: "Start the API and confirm readiness",
    body: (
      <div className="space-y-2 leading-relaxed text-neutral-700 dark:text-neutral-200">
        <p className="m-0">
          Hit <strong>live/ready</strong> probes and jot the <strong>version</strong> string for ticketing. The footer strip surfaces quick health cues in-product.
        </p>
        <p className="m-0">
          <Link href="/internal/health" className={OPERATOR_BODY_INLINE_LINK_CLASS}>
            Open admin health diagnostics →
          </Link>
        </p>
      </div>
    ),
  },
  {
    id: "create-request",
    title: "Create a structured architecture request",
    body: (
      <div className="space-y-2 leading-relaxed text-neutral-700 dark:text-neutral-200">
        <p className="m-0">Capture identity, constraints, and evidence through the wizard (same payload as POST /v1/architecture/request).</p>
        <p className="m-0">
          <Link href="/architecture/reviews/new" className={OPERATOR_BODY_INLINE_LINK_CLASS}>
            Launch new-review wizard →
          </Link>
        </p>
      </div>
    ),
  },
  {
    id: "execute",
    title: "Execute the architecture review pipeline",
    body: (
      <div className="space-y-2 leading-relaxed text-neutral-700 dark:text-neutral-200">
        <p className="m-0">
          The coordinator runs each stage; simulator mode completes quickly while tracked mode surfaces the Pipeline timeline inside review detail.
        </p>
        <p className="m-0">
          <Link
            href="/architecture/reviews"
            className={OPERATOR_BODY_INLINE_LINK_CLASS}
          >
            Open Reviews → pick your review →
          </Link>
        </p>
      </div>
    ),
  },
  {
    id: "commit",
    title: "Finalize the architecture review",
    body: (
      <div className="space-y-2 leading-relaxed text-neutral-700 dark:text-neutral-200">
        <p className="m-0">
          Finalization locks the reviewed package and materializes artifacts — it is required before sponsors can rely on exports from review detail.
        </p>
        <p className="m-0">
          <Link
            href="/architecture/reviews"
            className={OPERATOR_BODY_INLINE_LINK_CLASS}
          >
            Open Reviews → finalize from review detail →
          </Link>
        </p>
      </div>
    ),
  },
  {
    id: "review",
    title: "Review outputs and exports",
    body: (
      <div className="space-y-2 leading-relaxed text-neutral-700 dark:text-neutral-200">
        <p className="m-0">
          After finalize, review the package summary and artifact previews, then export the sponsor briefing from review detail when you need a portable handoff for stakeholders.
        </p>
      </div>
    ),
  },
];

function wizardHiddenForAutomation(): boolean {
  if (typeof window === "undefined") {
    return false;
  }

  if (process.env.NEXT_PUBLIC_SUPPRESS_CORE_PILOT_WIZARD === "1") {
    return true;
  }

  const navigatorLike = window.navigator as Navigator & { webdriver?: boolean };

  if (navigatorLike.webdriver === true) {
    return true;
  }

  return false;
}

/** Modal Core Pilot navigator — dialog only; opens via `CORE_PILOT_WIZARD_OPEN_EVENT` or Help/Onboarding links. */
export function CorePilotWizardLauncher() {
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const urlWizardOpen = parseCorePilotWizardOpenFromSearch(searchParams.get("pilotWizard"));
  const urlWizardStep = parseCorePilotWizardStepFromSearch(searchParams.get("pilotWizardStep"));
  const [hydrated, setHydrated] = useState(false);
  const [dialogOpen, setDialogOpenState] = useState(urlWizardOpen);
  const [suppressFabOffer, setSuppressFabOffer] = useState(false);
  const [state, dispatch] = useReducer(corePilotWizardReducer, createInitialCorePilotWizardState());
  const wizardUiRenderable = hydrated && !state.preferences.dontShowNavigator && !wizardHiddenForAutomation();

  const syncCorePilotWizardToUrl = useCallback(
    (open: boolean, stepIndex: number) => {
      const effectiveOpen = open && wizardUiRenderable;

      router.replace(
        corePilotWizardHrefFromSearch(
          searchParams.toString(),
          { open: effectiveOpen, stepIndex: effectiveOpen ? stepIndex : null },
          pathname,
        ),
        { scroll: false },
      );
    },
    [pathname, router, searchParams, wizardUiRenderable],
  );

  const setDialogOpen = useCallback(
    (open: boolean) => {
      setDialogOpenState(open);
      syncCorePilotWizardToUrl(open, state.stepIndex);
    },
    [state.stepIndex, syncCorePilotWizardToUrl],
  );

  /** Hydrate from localStorage once on mount. */
  useEffect(() => {
    try {
      const parsed = parseStoredCorePilotWizardState(window.localStorage.getItem(CORE_PILOT_WIZARD_STORAGE_KEY));
      dispatch({ type: "hydrate", state: parsed ?? createInitialCorePilotWizardState() });
    } catch {
      dispatch({ type: "hydrate", state: createInitialCorePilotWizardState() });
    }

    setHydrated(true);
  }, []);

  useEffect(() => {
    if (!hydrated) {
      return;
    }

    if (!wizardUiRenderable) {
      setDialogOpenState(false);

      if (urlWizardOpen) {
        syncCorePilotWizardToUrl(false, state.stepIndex);
      }

      return;
    }

    setDialogOpenState(urlWizardOpen);
  }, [hydrated, state.stepIndex, syncCorePilotWizardToUrl, urlWizardOpen, wizardUiRenderable]);

  useEffect(() => {
    if (urlWizardStep === null || !urlWizardOpen || !wizardUiRenderable) {
      return;
    }

    dispatch({ type: "goto", stepIndex: urlWizardStep });
  }, [urlWizardOpen, urlWizardStep, wizardUiRenderable]);

  /** Persist durable preferences + checkpoints. */
  useEffect(() => {
    if (!hydrated) {
      return;
    }

    try {
      window.localStorage.setItem(CORE_PILOT_WIZARD_STORAGE_KEY, stringifyCorePilotWizardState(state));
    } catch {
      /* private mode quota */
    }
  }, [hydrated, state]);

  useEffect(() => {
    function onWizardOpenRequested() {
      setDialogOpen(true);
    }

    window.addEventListener(CORE_PILOT_WIZARD_OPEN_EVENT, onWizardOpenRequested);

    return () => {
      window.removeEventListener(CORE_PILOT_WIZARD_OPEN_EVENT, onWizardOpenRequested);
    };
  }, [setDialogOpen]);

  const handleDialogChange = useCallback((open: boolean) => {
    setDialogOpen(open);

    if (!open) {
      dispatch({ type: "closePreserveProgress" });
    }
  }, [setDialogOpen]);

  useEffect(() => {
    if (!dialogOpen) {
      return;
    }

    syncCorePilotWizardToUrl(true, state.stepIndex);
  }, [dialogOpen, state.stepIndex, syncCorePilotWizardToUrl]);

  useEffect(() => {
    setSuppressFabOffer(false);
  }, [state.stepIndex]);

  const step = BLUEPRINT_STEPS[state.stepIndex] ?? BLUEPRINT_STEPS[0];
  const pct = Math.round(((state.stepIndex + 1) / CORE_PILOT_WIZARD_STEP_COUNT) * 100);
  const onLastScreen = state.stepIndex >= CORE_PILOT_WIZARD_STEP_COUNT - 1;
  const navigatorAllowed = wizardUiRenderable;

  function handlePrimaryAdvance() {
    if (state.status === "completed" && state.stepIndex === CORE_PILOT_WIZARD_STEP_COUNT - 1) {
      if (suppressFabOffer) {
        dispatch({ type: "suppressNavigator" });
      }

      setDialogOpen(false);

      return;
    }

    if (onLastScreen) {
      dispatch({ type: "markCompleted" });

      if (suppressFabOffer) {
        dispatch({ type: "suppressNavigator" });
      }

      setDialogOpen(false);

      return;
    }

    dispatch({ type: "next" });
  }

  if (!navigatorAllowed || !BLUEPRINT_STEPS.length) {
    return null;
  }

  return (
    <>
      <Dialog open={dialogOpen} onOpenChange={handleDialogChange}>
        <DialogContent
          className="max-h-[calc(100vh-3rem)] w-[min(100vw-2rem,32rem)] max-w-xl overflow-y-auto pb-10 sm:p-8"
          aria-describedby="core-pilot-wizard-body"
        >
          <DialogHeader className="space-y-4 text-left">
            <DialogDescription className="sr-only">
              Guided first architecture review checklist; progress saves locally in this browser.
            </DialogDescription>

            <div className="flex flex-wrap items-center gap-3">
              <DialogTitle>{step.title}</DialogTitle>

              <InAppHelpLink helpSlug="first-architecture-review" label={FIRST_ARCHITECTURE_REVIEW_PAGE_TITLE} />
            </div>

            <div className="space-y-3">
              <div className={cn("flex items-center justify-between font-semibold uppercase tracking-wide text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                <span>
                  Pilot step <span className="text-neutral-900 dark:text-neutral-100">{state.stepIndex + 1}</span> /{" "}
                  {CORE_PILOT_WIZARD_STEP_COUNT}
                </span>
                <span>{pct}%</span>
              </div>

              <Progress value={pct} className="h-1.5" />
            </div>
          </DialogHeader>

          <div id="core-pilot-wizard-body" className={cn("space-y-4 pb-8 text-neutral-800 dark:text-neutral-100", OPERATOR_TYPOGRAPHY.body)}>
            {step.body}
          </div>

          <DialogFooter className="space-y-3 sm:flex-row sm:items-start sm:justify-between sm:gap-4">
            {onLastScreen ? (
              <label className={cn("flex items-start gap-2 text-neutral-600 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
                <input
                  type="checkbox"
                  className="mt-1 h-4 w-4 shrink-0 rounded border border-neutral-400 text-teal-600 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-teal-600 dark:border-neutral-500 dark:bg-neutral-950"
                  checked={suppressFabOffer}
                  onChange={(e) => {
                    setSuppressFabOffer(e.target.checked);
                  }}
                />
                Don&apos;t show the guided review dialog again (preference stored on this browser)
              </label>
            ) : (
              <span className={cn("text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                Close anytime — progress saves in this browser. Reopen from Help, Onboarding, or the Core Pilot checklist on Home.
              </span>
            )}
            <div className="flex flex-col gap-2 sm:flex-row">
              <Button
                variant="outline"
                type="button"
                disabled={state.stepIndex === 0}
                onClick={() => {
                  dispatch({ type: "back" });
                }}
              >
                Back
              </Button>

              <Button type="button" variant="secondary" onClick={handlePrimaryAdvance}>
                {onLastScreen ? (state.status === "completed" ? "Done" : "Finish") : "Continue"}
              </Button>
            </div>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
