"use client";

import { useRef, type KeyboardEvent, type RefCallback } from "react";

import { cn } from "@/lib/utils";

import { OPERATOR_TYPOGRAPHY, OPERATOR_SELECTION } from "@/lib/design-tokens";
import {
  REPLAY_VALIDATION_MODES,
  type ReplayValidationModeDefinition,
} from "@/lib/replay-validation-workflow";

export type ReplayValidationModeSelectorProps = {
  readonly mode: string;
  readonly disabled?: boolean;
  readonly onModeChange: (mode: string) => void;
};

export function ReplayValidationModeSelector(props: ReplayValidationModeSelectorProps) {
  const { mode, disabled = false, onModeChange } = props;
  const optionRefs = useRef<Array<HTMLButtonElement | null>>([]);
  const selectedIndex = REPLAY_VALIDATION_MODES.findIndex((definition) => definition.mode === mode);
  const tabStopIndex = Math.max(0, selectedIndex);

  function handleArrowKey(event: KeyboardEvent<HTMLButtonElement>, index: number): void {
    if (disabled || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) {
      return;
    }

    let offset: number;
    switch (event.key) {
      case "ArrowDown":
      case "ArrowRight":
        offset = 1;
        break;
      case "ArrowUp":
      case "ArrowLeft":
        offset = -1;
        break;
      default:
        return;
    }

    event.preventDefault();
    const count = REPLAY_VALIDATION_MODES.length;
    const nextIndex = (index + offset + count) % count;
    optionRefs.current[nextIndex]?.focus();
    onModeChange(REPLAY_VALIDATION_MODES[nextIndex].mode);
  }

  return (
    <fieldset className="space-y-3" data-testid="replay-validation-mode-selector">
      <legend className={cn("text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>Validation depth</legend>
      <div className="grid gap-2" role="radiogroup" aria-label="Validation depth">
        {REPLAY_VALIDATION_MODES.map((definition, index) => (
          <ReplayValidationModeCard
            key={definition.mode}
            definition={definition}
            selected={selectedIndex === index}
            tabStop={tabStopIndex === index}
            disabled={disabled}
            optionRef={(element) => {
              optionRefs.current[index] = element;
            }}
            onSelect={() => onModeChange(definition.mode)}
            onKeyDown={(event) => handleArrowKey(event, index)}
          />
        ))}
      </div>
    </fieldset>
  );
}

type ReplayValidationModeCardProps = {
  readonly definition: ReplayValidationModeDefinition;
  readonly selected: boolean;
  readonly tabStop: boolean;
  readonly disabled: boolean;
  readonly optionRef: RefCallback<HTMLButtonElement>;
  readonly onSelect: () => void;
  readonly onKeyDown: (event: KeyboardEvent<HTMLButtonElement>) => void;
};

function ReplayValidationModeCard(props: ReplayValidationModeCardProps) {
  const { definition, selected, tabStop, disabled, optionRef, onSelect, onKeyDown } = props;

  return (
    <button
      ref={optionRef}
      type="button"
      role="radio"
      aria-checked={selected}
      tabIndex={tabStop ? 0 : -1}
      disabled={disabled}
      className={cn(
        "rounded-md border p-3 text-left transition-colors focus-visible:ring-2 focus-visible:ring-[var(--al-accent-border-focus)]",
        selected
          ? OPERATOR_SELECTION.tile
          : "border-neutral-200 bg-white hover:border-neutral-300 dark:border-neutral-800 dark:bg-neutral-950 dark:hover:border-neutral-700",
        disabled && "cursor-not-allowed opacity-60",
      )}
      data-testid={`replay-validation-mode-${definition.mode}`}
      onClick={onSelect}
      onKeyDown={onKeyDown}
    >
      <p className={cn("m-0 font-semibold text-neutral-900 dark:text-neutral-100", OPERATOR_TYPOGRAPHY.body)}>
        {definition.title}
      </p>
      <p className={cn("m-0 mt-1 text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>{definition.summary}</p>
      <ul className={cn("m-0 mt-2 list-disc space-y-1 pl-5 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
        {definition.bullets.map((bullet) => (
          <li key={bullet}>{bullet}</li>
        ))}
      </ul>
    </button>
  );
}
