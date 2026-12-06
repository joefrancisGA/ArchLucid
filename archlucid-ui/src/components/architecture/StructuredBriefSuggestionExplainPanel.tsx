"use client";

import { usePathname } from "next/navigation";
import { useCallback, useEffect, useId, useMemo, useRef, useState } from "react";

import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import {
  buildStructuredBriefSuggestionExplainCacheKey,
  explainStructuredBriefSuggestion,
  type StructuredBriefSuggestionKind,
} from "@/lib/api/structured-brief-suggestion-explain-api";
import { isApiRequestError } from "@/lib/api-request-error";
import type { ApiProblemDetails } from "@/lib/api-problem";
import {
  getStructuredBriefSuggestionExplainCache,
  setStructuredBriefSuggestionExplainCache,
} from "@/lib/architecture/structured-brief-suggestion-explain-cache";
import {
  parseStructuredBriefSuggestionExplainKeyFromSearch,
  structuredBriefSuggestionExplainDisclosureHrefFromSearch,
} from "@/lib/architecture/structured-brief-suggestion-explain-disclosure-url";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  GUIDED_INTAKE_EXPLAIN_SUGGESTION_BUTTON,
  GUIDED_INTAKE_EXPLAIN_SUGGESTION_LOADING,
  GUIDED_INTAKE_EXPLAIN_SUGGESTION_RETRY_BUTTON,
} from "@/lib/guided-intake-copy";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import { cn } from "@/lib/utils";
import { ChevronDown } from "lucide-react";

type StructuredBriefSuggestionExplainPanelProps = {
  readonly suggestionKind: StructuredBriefSuggestionKind;
  readonly suggestionText: string;
  readonly sourceText: string;
  readonly explainKey: string;
  readonly disabled?: boolean;
  readonly testId?: string;
};

type ExplanationInput = Pick<StructuredBriefSuggestionExplainPanelProps, "suggestionKind" | "suggestionText" | "sourceText">;
type ExplanationFailure = {
  message: string;
  problem: ApiProblemDetails | null;
  correlationId: string | null;
};
type ExplanationResult =
  | { input: ExplanationInput; status: "loading" }
  | { input: ExplanationInput; status: "ready"; explanation: string }
  | { input: ExplanationInput; status: "error"; error: ExplanationFailure };

/**
 * Disclosure that fetches a plain-English rationale on first open.
 * Confirm and Deny stay on the parent row; this panel only reveals copy.
 */
export function StructuredBriefSuggestionExplainPanel(
  props: StructuredBriefSuggestionExplainPanelProps,
): React.JSX.Element {
  const panelId = useId();
  const pathname = usePathname() ?? "/";
  const explainKey = props.explainKey.trim();
  const readOpenFromUrl = (): boolean => {
    const fromUrl = parseStructuredBriefSuggestionExplainKeyFromSearch(
      new URLSearchParams(typeof window === "undefined" ? "" : window.location.search).get(
        "structuredBriefSuggestionExplainKey",
      ),
    );

    return explainKey.length > 0 && fromUrl === explainKey;
  };
  const [open, setOpenState] = useState(() => readOpenFromUrl());
  const openRef = useRef(open);
  openRef.current = open;
  const input = useMemo<ExplanationInput>(() => ({
    suggestionKind: props.suggestionKind,
    suggestionText: props.suggestionText,
    sourceText: props.sourceText,
  }), [props.suggestionKind, props.suggestionText, props.sourceText]);
  const explanationInFlightRef = useRef<ExplanationInput | null>(null);
  const [result, setResult] = useState<ExplanationResult | null>(null);
  // The bookmark identifies the row, not the evolving source used to explain it.
  const selectedResult = result?.input === input ? result : null;
  const needsRefresh = result !== null && selectedResult === null;
  const loading = selectedResult?.status === "loading";
  const explanation = selectedResult?.status === "ready" ? selectedResult.explanation : null;
  const error = selectedResult?.status === "error" ? selectedResult.error : null;

  const syncOpenToUrl = useCallback(
    (nextOpen: boolean) => {
      commitHrefIfChanged(
        structuredBriefSuggestionExplainDisclosureHrefFromSearch(
          readWindowLocationSearch(),
          nextOpen ? explainKey : null,
          pathname,
        ),
        { notify: false },
      );
    },
    [explainKey, pathname],
  );

  const setOpen = useCallback(
    (nextOpen: boolean) => {
      if (openRef.current === nextOpen) {
        return;
      }

      openRef.current = nextOpen;
      setOpenState(nextOpen);
      syncOpenToUrl(nextOpen);
    },
    [syncOpenToUrl],
  );

  useEffect(() => {
    const syncOpenFromUrl = (): void => {
      const next = readOpenFromUrl();

      if (openRef.current === next) {
        return;
      }

      openRef.current = next;
      setOpenState(next);
    };

    syncOpenFromUrl();
    window.addEventListener("popstate", syncOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncOpenFromUrl);
    };
  }, [explainKey]);

  const loadExplanation = useCallback(async (): Promise<void> => {
    if (props.disabled === true || explanationInFlightRef.current === input) {
      return;
    }

    explanationInFlightRef.current = input;
    setResult({ input, status: "loading" });

    function complete(next: ExplanationResult): void {
      // An older request can populate its own cache entry, but never overwrite
      // the state of a request started for newer source text.
      setResult((current) => current?.input === input ? next : current);
    }

    try {
      const cacheKey = await buildStructuredBriefSuggestionExplainCacheKey(input);
      const cached = getStructuredBriefSuggestionExplainCache(cacheKey);

      if (cached !== null) {
        complete({ input, status: "ready", explanation: cached.explanation });
        return;
      }

      const response = await explainStructuredBriefSuggestion(input);
      setStructuredBriefSuggestionExplainCache(cacheKey, response);
      complete({ input, status: "ready", explanation: response.explanation });
    } catch (caught: unknown) {
      const failure = isApiRequestError(caught)
        ? { message: caught.message, problem: caught.problem, correlationId: caught.correlationId }
        : {
            message: caught instanceof Error ? caught.message : "Could not load explanation.",
            problem: null,
            correlationId: null,
          };
      complete({ input, status: "error", error: failure });
    } finally {
      if (explanationInFlightRef.current === input) {
        explanationInFlightRef.current = null;
      }
    }
  }, [input, props.disabled]);

  useEffect(() => {
    // Opening a fresh row is an explicit request. Editing an already explained
    // brief must not dispatch an AI request for each intermediate input.
    if (open && result === null) {
      void loadExplanation();
    }
  }, [open, result, loadExplanation]);

  return (
    <Collapsible
      open={open}
      onOpenChange={setOpen}
      data-testid={props.testId ?? "structured-brief-suggestion-explain"}
    >
      <CollapsibleTrigger asChild>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={props.disabled === true}
          aria-expanded={open}
          aria-controls={panelId}
          className="gap-1"
        >
          <span>{GUIDED_INTAKE_EXPLAIN_SUGGESTION_BUTTON}</span>
          <ChevronDown
            className={cn("h-3.5 w-3.5 shrink-0 transition-transform", open ? "rotate-180" : "rotate-0")}
            aria-hidden
          />
        </Button>
      </CollapsibleTrigger>
      <CollapsibleContent
        id={panelId}
        className="mt-2 rounded-md border border-neutral-200 bg-neutral-50 p-3 dark:border-neutral-700 dark:bg-neutral-900/60"
        data-testid={props.testId ? `${props.testId}-panel` : "structured-brief-suggestion-explain-panel"}
      >
        {needsRefresh ? (
          <div className="space-y-2">
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} role="status">
              The suggestion or its source changed.
            </p>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={props.disabled === true}
              onClick={() => void loadExplanation()}
            >
              Refresh explanation
            </Button>
          </div>
        ) : null}
        {loading ? (
          <p
            className={cn("m-0", OPERATOR_TYPOGRAPHY.helper, "text-neutral-600 dark:text-neutral-400")}
            role="status"
          >
            {GUIDED_INTAKE_EXPLAIN_SUGGESTION_LOADING}
          </p>
        ) : null}
        {error !== null ? (
          <div className="space-y-2">
            <OperatorApiProblem
              problem={error.problem}
              fallbackMessage={error.message}
              correlationId={error.correlationId}
            />
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={props.disabled === true || loading}
              data-testid={props.testId ? `${props.testId}-retry` : "structured-brief-suggestion-explain-retry"}
              onClick={() => {
                void loadExplanation();
              }}
            >
              {GUIDED_INTAKE_EXPLAIN_SUGGESTION_RETRY_BUTTON}
            </Button>
          </div>
        ) : null}
        {explanation !== null && error === null && !loading ? (
          <p className={cn("m-0 text-neutral-800 dark:text-neutral-100", OPERATOR_TYPOGRAPHY.body)}>
            {explanation}
          </p>
        ) : null}
      </CollapsibleContent>
    </Collapsible>
  );
}
