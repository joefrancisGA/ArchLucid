"use client";

import { cn } from "@/lib/utils";
import { TOOLTIP_TYPOGRAPHY } from "@/lib/design-tokens";

import { useState, type ReactNode } from "react";

import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { GLOSSARY_DEFINITIONS, type GlossaryDefinitionId } from "@/lib/glossary-definitions";
import { useGlossaryFirstSessionPulse } from "./use-glossary-first-session-pulse";

export type GlossaryTermProps = {
  termId: GlossaryDefinitionId;
  children: ReactNode;
  /** If false, first-visit pulse animation to the underline is skipped. */
  pulseOnFirstSession?: boolean;
};

const SEEN_KEY_PREFIX = "glossary-definition-seen-";

/**
 * Core glossary term: short text in a Radix tooltip, optional inline expansion for the long definition (“Learn more”).
 * Wrap with `TooltipProvider` (see `AppShellClient`). Distinct from {@link GlossaryTooltip}, which uses the full `glossary-terms` catalog.
 */
export function GlossaryTerm({ termId, children, pulseOnFirstSession = true }: GlossaryTermProps) {
  const entry = GLOSSARY_DEFINITIONS[termId];
  const firstPulse = useGlossaryFirstSessionPulse(SEEN_KEY_PREFIX + termId, pulseOnFirstSession);
  const [learnMoreOpen, setLearnMoreOpen] = useState(false);

  return (
    <Tooltip
      onOpenChange={(open) => {
        if (!open) {
          setLearnMoreOpen(false);
        }
      }}
    >
      <TooltipTrigger asChild>
        <span
          tabIndex={0}
          className={cn(
            "cursor-help border-b border-dotted border-neutral-500 text-inherit underline-offset-2 dark:border-neutral-400",
            "focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary",
            firstPulse && "motion-safe:animate-pulse",
          )}
        >
          {children}
        </span>
      </TooltipTrigger>
      <TooltipContent side="top" className="pointer-events-auto max-w-sm py-2">
        <p className={cn("m-0", TOOLTIP_TYPOGRAPHY.title)}>{entry.displayLabel}</p>
        <p className={cn("mb-0 mt-1.5 leading-snug", TOOLTIP_TYPOGRAPHY.body)}>{entry.shortDefinition}</p>
        <p className={cn("mb-0 mt-2", TOOLTIP_TYPOGRAPHY.body)}>
          <button
            type="button"
            className={cn("m-0 cursor-pointer border-0 bg-transparent p-0", TOOLTIP_TYPOGRAPHY.link)}
            aria-expanded={learnMoreOpen}
            onClick={() => setLearnMoreOpen((prev) => !prev)}
          >
            {learnMoreOpen ? "Show less" : "Learn more"}
          </button>
        </p>
        {learnMoreOpen ? (
          <p
            className={cn(
              "mb-0 mt-2 border-t border-[var(--al-tooltip-divider)] pt-2 leading-snug",
              TOOLTIP_TYPOGRAPHY.body,
            )}
          >
            {entry.longDefinition}
          </p>
        ) : null}
      </TooltipContent>
    </Tooltip>
  );
}
