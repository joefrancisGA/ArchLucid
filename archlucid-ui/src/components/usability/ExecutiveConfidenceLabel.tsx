
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

type ExecutiveConfidenceLabelProps = {
  readonly confidenceLevel: "high" | "medium" | "low" | "unknown";
  readonly className?: string;
};

const EXECUTIVE_CONFIDENCE_COPY: Record<ExecutiveConfidenceLabelProps["confidenceLevel"], string> = {
  high: "High confidence — executive summary aligns with cited evidence",
  medium: "Medium confidence — validate before executive readout",
  low: "Low confidence — directional for executives only",
  unknown: "Executive confidence not yet assessed",
};

/** Plain-language confidence label for executive dashboard surfaces. */
export function ExecutiveConfidenceLabel(props: ExecutiveConfidenceLabelProps) {
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full border px-2 py-0.5 font-medium",
        OPERATOR_TYPOGRAPHY.helper,
        props.confidenceLevel === "high"
          ? "border-neutral-300 bg-neutral-50 text-al-text-primary dark:border-neutral-700 dark:bg-neutral-900 dark:text-neutral-100"
          : props.confidenceLevel === "medium"
            ? "border-amber-300 bg-amber-50 text-amber-900 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-200"
            : "border-neutral-300 bg-neutral-100 text-neutral-800 dark:border-neutral-600 dark:bg-neutral-800 dark:text-neutral-200",
        props.className,
      )}
      data-testid="executive-confidence-label"
    >
      {EXECUTIVE_CONFIDENCE_COPY[props.confidenceLevel]}
    </span>
  );
}