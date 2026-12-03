import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
/**
 * Non-interactive placeholder shown while the React Flow chunk loads or initializes.
 * Shows a neutral loading silhouette without inventing graph node names or relationships.
 */
export function GraphStaticFallback() {
  return (
    <div
      className="flex min-h-[320px] w-full flex-col items-center justify-center gap-4 rounded-lg border border-dashed border-neutral-300 bg-gradient-to-b from-neutral-50/90 to-white px-4 py-6 dark:border-neutral-700 dark:from-neutral-900/35 dark:to-neutral-950/80"
      data-testid="graph-static-fallback"
      role="status"
      aria-label="Loading the architecture graph. These boxes are not nodes stored on this review." aria-live="polite"
    >
      <svg
        viewBox="0 0 440 200"
        className="h-32 w-full max-w-md text-neutral-700/90 dark:text-neutral-300/90"
        xmlns="http://www.w3.org/2000/svg"
        aria-hidden
      >
        <defs>
          <linearGradient id="graphFallbackEdge" x1="0%" y1="0%" x2="100%" y2="0%">
            <stop offset="0%" stopColor="currentColor" stopOpacity="0.35" />
            <stop offset="100%" stopColor="currentColor" stopOpacity="0.85" />
          </linearGradient>
        </defs>
        <line
          x1="48"
          y1="100"
          x2="392"
          y2="100"
          stroke="url(#graphFallbackEdge)"
          strokeWidth="3"
          strokeLinecap="round"
        />
        <g fill="currentColor">
          <rect x="20" y="72" width="56" height="56" rx="10" opacity="0.9" />
          <rect x="120" y="72" width="56" height="56" rx="10" opacity="0.85" />
          <rect x="220" y="64" width="72" height="72" rx="12" opacity="1" />
          <rect x="336" y="72" width="56" height="56" rx="10" opacity="0.85" />
          <rect x="396" y="72" width="40" height="56" rx="10" opacity="0.75" />
        </g>
      </svg>
      <p className={cn("m-0 max-w-md text-center leading-snug text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
        Loading the architecture graph. These boxes are not nodes stored on this review.
      </p>
    </div>
  );
}
