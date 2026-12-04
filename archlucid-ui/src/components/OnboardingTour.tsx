"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_BODY_INLINE_LINK_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useCallback, useEffect, useLayoutEffect, useRef, useState, useSyncExternalStore, type SetStateAction } from "react";

import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";

import { Button } from "@/components/ui/button";
import { useFocusTrap } from "@/hooks/useFocusTrap";
import { getKeyboardEventDialog, isUnclaimedEscape } from "@/lib/keyboard-event-scope";
import {
  ONBOARDING_TOUR_DONE_LINK_HREF,
  ONBOARDING_TOUR_DONE_LINK_LABEL,
  OPERATOR_ONBOARDING_TOUR_STEPS,
} from "@/lib/operator/operator-onboarding-tour-steps";
import {
  isWelcomeModalVisible,
  subscribeWelcomeModalVisible,
} from "@/lib/operator/operator-onboarding-coordination";
import {
  ARCHLUCID_ONBOARDING_TOUR_START_EVENT,
  writeOnboardingTourCompleted,
} from "@/lib/onboarding-tour";
import {
  onboardingTourOverlayHrefFromSearch,
  parseOnboardingTourOpenFromSearch,
  parseOnboardingTourStepFromSearch,
} from "@/lib/tour/onboarding-tour-overlay-url";

type Rect = { top: number; left: number; width: number; height: number };

/**
 * Guided operator tour: spotlight via box-shadow. Starts from the welcome modal, Help, or registration handoff — never
 * alongside the welcome modal.
 */
export function OnboardingTour() {
  const pathname = usePathname() ?? "/";
  const welcomeModalVisible = useSyncExternalStore(
    subscribeWelcomeModalVisible,
    isWelcomeModalVisible,
    () => false,
  );
  const steps = OPERATOR_ONBOARDING_TOUR_STEPS;
  const readTourStateFromUrl = (): { open: boolean; stepIndex: number } => {
    const params = new URLSearchParams(typeof window === "undefined" ? "" : window.location.search);
    const urlStep = parseOnboardingTourStepFromSearch(params.get("onboardingTourStep"));

    return {
      open: parseOnboardingTourOpenFromSearch(params.get("onboardingTourOpen")),
      stepIndex: urlStep ?? 0,
    };
  };
  const initialTour = readTourStateFromUrl();
  const [open, setOpenState] = useState(() => initialTour.open);
  const [stepIndex, setStepIndexState] = useState(() => initialTour.stepIndex);
  const openRef = useRef(open);
  openRef.current = open;
  const stepIndexRef = useRef(stepIndex);
  stepIndexRef.current = stepIndex;
  const [highlight, setHighlight] = useState<Rect | null>(null);
  const cardRef = useRef<HTMLDivElement>(null);
  const tourVisible = open && !welcomeModalVisible;
  useFocusTrap(cardRef, tourVisible);

  const step = steps[Math.min(stepIndex, steps.length - 1)];

  const stepCount = steps.length;

  const targetSelector = step.targetSelector;

  const syncTourToUrl = useCallback(
    (state: { open: boolean; stepIndex: number }) => {
      commitHrefIfChanged(
        onboardingTourOverlayHrefFromSearch(readWindowLocationSearch(), state, pathname),
        { notify: false },
      );
    },
    [pathname],
  );

  const setOpen = useCallback(
    (value: SetStateAction<boolean>) => {
      setOpenState((current) => {
        const next = typeof value === "function" ? value(current) : value;

        if (openRef.current === next) {
          return current;
        }

        openRef.current = next;
        syncTourToUrl({ open: next, stepIndex: stepIndexRef.current });

        return next;
      });
    },
    [syncTourToUrl],
  );

  const setStepIndex = useCallback(
    (value: SetStateAction<number>) => {
      setStepIndexState((current) => {
        const next = typeof value === "function" ? value(current) : value;

        if (stepIndexRef.current === next) {
          return current;
        }

        stepIndexRef.current = next;
        syncTourToUrl({ open: openRef.current, stepIndex: next });

        return next;
      });
    },
    [syncTourToUrl],
  );

  const closeAndPersist = useCallback(() => {
    writeOnboardingTourCompleted();
    setOpen(false);
    setStepIndex(0);
    setHighlight(null);
  }, [setOpen, setStepIndex]);

  const updateHighlight = useCallback(() => {
    if (!targetSelector) {
      setHighlight(null);

      return;
    }

    const el = document.querySelector(targetSelector);

    if (!(el instanceof HTMLElement)) {
      setHighlight(null);

      return;
    }

    const r = el.getBoundingClientRect();
    const pad = 6;

    setHighlight({
      top: r.top - pad,
      left: r.left - pad,
      width: r.width + pad * 2,
      height: r.height + pad * 2,
    });
  }, [targetSelector]);

  useLayoutEffect(() => {
    if (!open) {
      return;
    }

    updateHighlight();
  }, [open, stepIndex, updateHighlight, pathname]);

  useEffect(() => {
    if (!open) {
      return;
    }

    function onResizeOrScroll() {
      updateHighlight();
    }

    window.addEventListener("resize", onResizeOrScroll);
    window.addEventListener("scroll", onResizeOrScroll, true);

    const obs = new ResizeObserver(() => {
      onResizeOrScroll();
    });

    obs.observe(document.body);

    return () => {
      window.removeEventListener("resize", onResizeOrScroll);
      window.removeEventListener("scroll", onResizeOrScroll, true);
      obs.disconnect();
    };
  }, [open, updateHighlight]);

  useEffect(() => {
    if (!tourVisible) {
      return;
    }

    const node = cardRef.current?.querySelector<HTMLElement>("button");

    node?.focus();
  }, [tourVisible, stepIndex]);

  useEffect(() => {
    function onStart() {
      setStepIndex(0);
      setOpen(true);
    }

    window.addEventListener(ARCHLUCID_ONBOARDING_TOUR_START_EVENT, onStart);

    return () => {
      window.removeEventListener(ARCHLUCID_ONBOARDING_TOUR_START_EVENT, onStart);
    };
  }, [setOpen, setStepIndex]);

  useEffect(() => {
    const syncTourFromUrl = (): void => {
      const params = new URLSearchParams(window.location.search);
      const urlOpen = parseOnboardingTourOpenFromSearch(params.get("onboardingTourOpen"));

      if (!urlOpen) {
        if (openRef.current) {
          openRef.current = false;
          setOpenState(false);
        }

        return;
      }

      if (!openRef.current) {
        openRef.current = true;
        setOpenState(true);
      }

      const urlStep = parseOnboardingTourStepFromSearch(params.get("onboardingTourStep"));

      if (urlStep !== null) {
        const nextStep = Math.min(urlStep, steps.length - 1);

        if (stepIndexRef.current !== nextStep) {
          stepIndexRef.current = nextStep;
          setStepIndexState(nextStep);
        }
      }
    };

    syncTourFromUrl();
    window.addEventListener("popstate", syncTourFromUrl);

    return () => {
      window.removeEventListener("popstate", syncTourFromUrl);
    };
  }, [steps.length]);

  useEffect(() => {
    if (!tourVisible) {
      return;
    }

    function onKeyDown(e: KeyboardEvent) {
      const dialog = getKeyboardEventDialog(e.target);
      if (isUnclaimedEscape(e) && (dialog === null || dialog === cardRef.current)) {
        e.preventDefault();
        closeAndPersist();
      }
    }

    window.addEventListener("keydown", onKeyDown);

    return () => {
      window.removeEventListener("keydown", onKeyDown);
    };
  }, [tourVisible, closeAndPersist]);

  if (!tourVisible) {
    return null;
  }

  return (
    <div className="pointer-events-none fixed inset-0 z-[10000]" aria-hidden={false}>
      <button
        type="button"
        tabIndex={-1}
        className="pointer-events-auto fixed inset-0 border-0 bg-black/45 p-0 dark:bg-black/55"
        onClick={() => {
          closeAndPersist();
        }}
        aria-label="Dismiss tour"
      />

      {highlight !== null ? (
        <div
          className="pointer-events-none fixed z-[10001] rounded-md ring-2 ring-neutral-500 ring-offset-2 ring-offset-transparent dark:ring-neutral-400"
          style={{
            top: highlight.top,
            left: highlight.left,
            width: highlight.width,
            height: highlight.height,
            boxShadow: "0 0 0 9999px rgba(0,0,0,0.45)",
          }}
        />
      ) : null}

      <div
        ref={cardRef}
        className="pointer-events-auto fixed bottom-6 left-1/2 z-[10002] w-[min(22rem,calc(100vw-2rem))] -translate-x-1/2"
        role="dialog"
        aria-modal="true"
        aria-labelledby="onboarding-tour-title"
      >
        <div className="rounded-lg border border-neutral-200 bg-white p-4 shadow-xl dark:border-neutral-700 dark:bg-neutral-900">
          <p className={cn("m-0 font-semibold uppercase tracking-wide text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
            {stepIndex + 1} of {stepCount}
          </p>
          <h2 id="onboarding-tour-title" className={cn("m-0 mt-1 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
            {step.title}
          </h2>
          <p className={cn("m-0 mt-2 leading-relaxed text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>{step.body}</p>
          {step.id === "done" ? (
            <p className={cn("m-0 mt-3", OPERATOR_TYPOGRAPHY.body)}>
              <Link
                className={OPERATOR_BODY_INLINE_LINK_CLASS}
                href={ONBOARDING_TOUR_DONE_LINK_HREF}
              >
                {ONBOARDING_TOUR_DONE_LINK_LABEL}
              </Link>
            </p>
          ) : null}
          <div className="mt-4 flex flex-wrap items-center justify-end gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              className="text-neutral-600 dark:text-neutral-400"
              onClick={() => {
                closeAndPersist();
              }}
            >
              Skip
            </Button>
            {stepIndex < stepCount - 1 ? (
              <Button
                type="button"
                size="sm"
                onClick={() => {
                  setStepIndex((i) => Math.min(i + 1, stepCount - 1));
                }}
              >
                Next
              </Button>
            ) : (
              <Button
                type="button"
                size="sm"
                onClick={() => {
                  closeAndPersist();
                }}
              >
                Done
              </Button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

