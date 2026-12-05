import type { JSX } from "react";

import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { CONTRADICTION_LIMIT, CONTRADICTION_STATUS } from "@/lib/findings/evidence-contradiction-review";

export type ArchitectureGraphContradictionAsideProps = {
  readonly contradictionAlternatives: readonly string[];
  readonly className?: string;
};

/** Advisory unresolved-evidence note for architecture topology views (not a graph edge). */
export function ArchitectureGraphContradictionAside(
  props: ArchitectureGraphContradictionAsideProps,
): JSX.Element | null {
  if (props.contradictionAlternatives.length === 0) {
    return null;
  }

  return (
    <aside
      aria-label={CONTRADICTION_STATUS}
      className={cn("rounded-md border border-al-border px-3 py-2", props.className)}
      data-testid="architecture-graph-contradiction-aside"
    >
      <p className={OPERATOR_TYPOGRAPHY.body}>{CONTRADICTION_STATUS}</p>
      <ul className="list-disc pl-4">
        {props.contradictionAlternatives.map((values) => (
          <li key={values}>Recorded alternatives: {values}</li>
        ))}
      </ul>
      <p className={OPERATOR_TYPOGRAPHY.helper}>{CONTRADICTION_LIMIT}</p>
    </aside>
  );
}