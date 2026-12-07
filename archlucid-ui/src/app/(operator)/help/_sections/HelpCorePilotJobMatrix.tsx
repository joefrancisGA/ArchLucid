import Link from "next/link";

import { StatusTag } from "@/components/ui/status-tag";
import {
  CORE_PILOT_HELP_IA_DUAL_HEADING,
  CORE_PILOT_HELP_JOB_MATRIX,
  CORE_PILOT_HELP_JOB_MATRIX_TEST_ID,
} from "@/lib/core-pilot-help-ia-dual";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

function JobMatrixRow(props: {
  readonly label: string;
  readonly href?: string;
  readonly isCurrent?: boolean;
}): React.ReactElement {
  if (props.isCurrent === true) {
    return (
      <span className="flex shrink-0 flex-wrap items-center gap-2">
        <span
          className="font-medium text-al-text-primary"
          aria-current="page"
          data-testid="help-core-pilot-job-matrix-current"
        >
          {props.label}
        </span>
        <StatusTag kind="ready" label="Current guide" />
      </span>
    );
  }

  if (props.href === undefined || props.href.length === 0) {
    return <span className="shrink-0 font-medium text-al-text-primary">{props.label}</span>;
  }

  return (
    <Link className={cn(OPERATOR_LINK.inline, "shrink-0 font-medium")} href={props.href}>
      {props.label}
    </Link>
  );
}

/** Job-matrix IA dual for full first-review guide vs evidence-only fast path (TB-1683). */
export function HelpCorePilotJobMatrix(): React.JSX.Element {
  return (
    <section
      aria-labelledby="help-core-pilot-job-matrix-heading"
      data-testid={CORE_PILOT_HELP_JOB_MATRIX_TEST_ID}
    >
      <h2
        id="help-core-pilot-job-matrix-heading"
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
      >
        {CORE_PILOT_HELP_IA_DUAL_HEADING}
      </h2>
      <ul className={cn("m-0 mt-2 list-none space-y-2 p-0", OPERATOR_TYPOGRAPHY.body)}>
        {CORE_PILOT_HELP_JOB_MATRIX.map((row) => (
          <li key={row.label} className="flex flex-col gap-0.5 sm:flex-row sm:items-baseline sm:gap-2">
            <JobMatrixRow label={row.label} href={row.href} isCurrent={row.isCurrent} />
            <span className="text-al-text-secondary">{row.when}</span>
          </li>
        ))}
      </ul>
    </section>
  );
}