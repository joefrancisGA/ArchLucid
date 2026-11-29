import Link from "next/link";

import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export function CorePilotReviewStatusUnavailable(): React.JSX.Element {
  return (
    <p
      role="status"
      data-testid="core-pilot-review-status-unavailable"
      className={cn("m-0 rounded-md border border-neutral-200 px-3 py-2 dark:border-neutral-700", OPERATOR_TYPOGRAPHY.helper)}
    >
      We couldn&apos;t confirm your first review status.{" "}
      <Link href="/architecture/reviews" className={OPERATOR_LINK.nav}>
        Open Reviews
      </Link>
    </p>
  );
}
