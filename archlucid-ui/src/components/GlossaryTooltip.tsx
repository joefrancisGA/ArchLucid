"use client";

import Link from "next/link";
import { cn } from "@/lib/utils";
import { TOOLTIP_TYPOGRAPHY } from "@/lib/design-tokens";

import type { ReactNode } from "react";

import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { type GlossaryTermEntry, type GlossaryTermKey, GLOSSARY_TERMS } from "@/lib/glossary-terms";
import { useGlossaryFirstSessionPulse } from "./use-glossary-first-session-pulse";

export type GlossaryTooltipProps = {
  termKey: GlossaryTermKey;
  children: ReactNode;
  /** If false, first-visit pulse animation to the underline is skipped. */
  pulseOnFirstSession?: boolean;
};

const SEEN_KEY_PREFIX = "glossary-seen-";

/**
 * Dotted inline term with a short definition, optional “Learn more” to `/help/glossary`, and optional first-visit pulse.
 * Use within an app region wrapped by `TooltipProvider` (see `AppShellClient`).
 */
export function GlossaryTooltip({ termKey, children, pulseOnFirstSession = true }: GlossaryTooltipProps) {
  const entry: GlossaryTermEntry = GLOSSARY_TERMS[termKey];
  const firstPulse = useGlossaryFirstSessionPulse(SEEN_KEY_PREFIX + termKey, pulseOnFirstSession);

  return (
    <Tooltip>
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
        <p className={cn("m-0", TOOLTIP_TYPOGRAPHY.title)}>{entry.term}</p>
        <p className={cn("mb-0 mt-1.5 leading-snug", TOOLTIP_TYPOGRAPHY.body)}>{entry.definition}</p>
        {entry.docLink !== undefined ? (
          <p className={cn("mb-0 mt-2", TOOLTIP_TYPOGRAPHY.body)}>
            <Link className={TOOLTIP_TYPOGRAPHY.link} href={entry.docLink}>
              Learn more in glossary →
            </Link>
          </p>
        ) : null}
      </TooltipContent>
    </Tooltip>
  );
}
