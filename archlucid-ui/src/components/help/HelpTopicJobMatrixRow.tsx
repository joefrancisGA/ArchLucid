import Link from "next/link";

import { StatusTag } from "@/components/ui/status-tag";
import { OPERATOR_LINK } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export function HelpTopicJobMatrixRow(props: {
  readonly label: string;
  readonly href?: string;
  readonly isCurrent?: boolean;
  readonly currentTestId?: string;
}): React.ReactElement {
  if (props.isCurrent === true) {
    return (
      <span className="flex shrink-0 flex-wrap items-center gap-2">
        <span
          className="font-medium text-al-text-primary"
          aria-current="page"
          data-testid={props.currentTestId}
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