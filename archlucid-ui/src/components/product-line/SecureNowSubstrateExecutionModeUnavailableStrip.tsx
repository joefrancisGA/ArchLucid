import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type SecureNowSubstrateExecutionModeUnavailableStripProps = {
  readonly testId: string;
  readonly line: string;
  readonly ariaLabel: string;
};

export function SecureNowSubstrateExecutionModeUnavailableStrip(
  props: SecureNowSubstrateExecutionModeUnavailableStripProps,
): React.JSX.Element {
  const td = props.testId;

  return (
    <section
      className={cn(
        "rounded-md border border-neutral-200 bg-al-surface-raised px-3 py-3 dark:border-neutral-800",
        OPERATOR_TYPOGRAPHY.body,
      )}
      data-testid={td}
      aria-label={props.ariaLabel}
    >
      <p
        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid={td + "-execution-mode-unavailable"}
      >
        {props.line}
      </p>
    </section>
  );
}
