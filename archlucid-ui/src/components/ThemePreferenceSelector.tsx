"use client";

import { Check } from "lucide-react";

import { PreferenceAccountSyncStatus } from "@/components/preferences/PreferenceAccountSyncStatus";
import { cn } from "@/lib/utils";

import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  COLOR_MODE_ACCOUNT_SYNC_LOCAL_ONLY_MESSAGE,
  type ColorModePreference,
} from "@/lib/color-mode-preference";
import { useUserAppearancePreference } from "@/lib/use-user-appearance-preference";

const THEME_OPTIONS: ReadonlyArray<{
  readonly value: ColorModePreference;
  readonly label: string;
  readonly description: string;
  readonly previewClassName: string;
}> = [
  {
    value: "system",
    label: "System",
    description: "Follow this device's appearance setting.",
    previewClassName: "bg-gradient-to-r from-white via-neutral-200 to-neutral-800",
  },
  {
    value: "light",
    label: "Light",
    description: "Always use the light appearance.",
    previewClassName: "bg-white border border-neutral-300",
  },
  {
    value: "dark",
    label: "Dark",
    description: "Always use the dark appearance.",
    previewClassName: "bg-neutral-900",
  },
];

type Props = {
  readonly helperText?: string;
  readonly fieldsetLabelledById?: string;
};

/** Accessible radio-card theme selector backed by account preferences. */
export function ThemePreferenceSelector(props: Props) {
  const { preference, mounted, accountSyncState, setAndPersist } = useUserAppearancePreference();

  if (!mounted) {
    return <div aria-hidden="true" className="h-28 w-full" data-testid="theme-preference-loading" />;
  }

  return (
    <div className="space-y-3" data-testid="theme-preference-selector">
      <fieldset aria-labelledby={props.fieldsetLabelledById}>
        <div className="grid gap-3 sm:grid-cols-3">
          {THEME_OPTIONS.map((option) => {
            const selected = preference === option.value;
            const inputId = `theme-preference-${option.value}`;
            const labelId = `theme-preference-${option.value}-label`;
            const descriptionId = `theme-preference-${option.value}-description`;

            return (
              <label
                key={option.value}
                htmlFor={inputId}
                className={cn(
                  "relative block cursor-pointer rounded-lg border p-3 transition-colors",
                  "focus-within:outline focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-[var(--al-accent-border-focus)]",
                  "forced-colors:border forced-colors:outline-offset-2",
                  selected
                    ? "border-neutral-500 bg-neutral-50/80 ring-2 ring-neutral-400/30 dark:border-neutral-500 dark:bg-neutral-900/40 dark:ring-neutral-400/30 forced-colors:outline"
                    : "border-neutral-200 bg-al-surface-raised hover:border-neutral-300 dark:border-neutral-700 dark:hover:border-neutral-600",
                )}
                data-testid={`theme-preference-option-${option.value}`}
              >
                <input
                  id={inputId}
                  type="radio"
                  name="theme-preference"
                  className="peer sr-only"
                  value={option.value}
                  checked={selected}
                  aria-labelledby={labelId}
                  aria-describedby={descriptionId}
                  onChange={() => setAndPersist(option.value)}
                />
                {selected ? (
                  <span
                    className="absolute right-3 top-3 inline-flex items-center gap-1 text-al-text-secondary dark:text-neutral-300"
                    aria-hidden="true"
                  >
                    <Check className="h-4 w-4" />
                    <span className={cn("font-medium", OPERATOR_TYPOGRAPHY.helper)}>Selected</span>
                  </span>
                ) : null}
                <div
                  className={cn("mb-3 h-10 w-full rounded-md", option.previewClassName)}
                  aria-hidden="true"
                />
                <p id={labelId} className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>{option.label}</p>
                <p
                  id={descriptionId}
                  className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                >
                  {option.description}
                </p>
              </label>
            );
          })}
        </div>
      </fieldset>
      <PreferenceAccountSyncStatus
        accountSyncState={accountSyncState}
        localOnlyMessage={COLOR_MODE_ACCOUNT_SYNC_LOCAL_ONLY_MESSAGE}
        testIdPrefix="theme-preference"
      />
      {props.helperText ? (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{props.helperText}</p>
      ) : null}
    </div>
  );
}
