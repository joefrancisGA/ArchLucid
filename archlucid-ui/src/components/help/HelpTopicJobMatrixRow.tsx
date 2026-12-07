import Link from "next/link";

import { StatusTag } from "@/components/ui/status-tag";
import { OPERATOR_LINK } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type HelpTopicJobMatrixRowProps = {
  readonly label: string;
  readonly when: string;
  readonly href?: string;
  readonly isCurrent?: boolean;
  readonly currentTestId?: string;
};

/** Current row in a diligence help topic job matrix (aria-current + visible Current guide tag). */
export function HelpTopicJobMatrixRow(props: HelpTopicJobMatrixRowProps): React.ReactElement {
  const isCurrent = props.isCurrent === true;

  return (
    <li className="flex flex-col gap-0.5 sm:flex-row sm:items-baseline sm:gap-2">
      {isCurrent ? (
        <span className="flex shrink-0 flex-wrap items-center gap-2">
          <span
            className="shrink-0 font-medium text-al-text-primary"
            aria-current="page"
            data-testid={props.currentTestId}
          >
            {props.label}
          </span>
          <StatusTag kind="ready" label="Current guide" />
        </span>
      ) : props.href !== undefined ? (
        <Link className={cn(OPERATOR_LINK.inline, "shrink-0 font-medium")} href={props.href}>
          {props.label}
        </Link>
      ) : (
        <span className="shrink-0 font-medium text-al-text-primary">{props.label}</span>
      )}
      <span className="text-al-text-secondary">{props.when}</span>
    </li>
  );
}