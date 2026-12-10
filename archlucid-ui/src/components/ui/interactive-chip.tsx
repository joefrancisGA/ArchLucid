import { cn } from "@/lib/utils";
import Link from "next/link";
import type { MouseEvent, ReactElement, ReactNode } from "react";

import { DESIGN_TOKENS } from "@/lib/design-tokens";

export type InteractiveChipProps = {
  readonly children: ReactNode;
  readonly href?: string;
  readonly scroll?: boolean;
  readonly onClick?: (event: MouseEvent<HTMLAnchorElement | HTMLButtonElement>) => void;
  readonly className?: string;
  readonly "aria-label"?: string;
  readonly "aria-pressed"?: boolean | "true" | "false";
  readonly "aria-current"?: boolean | "page" | "step" | "location" | "date" | "time";
  readonly "aria-describedby"?: string;
  readonly "aria-disabled"?: boolean;
  readonly tabIndex?: number;
  readonly disabled?: boolean;
  readonly "data-testid"?: string;
};

/** Interactive filter/action chip shell — navigation or toggle affordance, not read-only metadata. */
export function InteractiveChip(props: InteractiveChipProps): ReactElement {
  const shell = cn(DESIGN_TOKENS.interactive.chip, DESIGN_TOKENS.accent.focusRing, props.className);
  const ariaDisabled = props.disabled === true || props["aria-disabled"] === true;
  const accessibleProps = {
    "aria-label": props["aria-label"],
    "aria-pressed": props["aria-pressed"],
    "aria-describedby": props["aria-describedby"],
    "aria-disabled": ariaDisabled || undefined,
    "data-testid": props["data-testid"],
  };

  if (props.href !== undefined && props.href.trim().length > 0) {
    const linkProps = { ...accessibleProps, "aria-current": props["aria-current"], className: shell };

    // tabIndex and aria-disabled alone do not stop browser link navigation.
    if (ariaDisabled) {
      return <a {...linkProps} role="link" tabIndex={-1}>{props.children}</a>;
    }

    return (
      <Link
        {...linkProps}
        className={cn(linkProps.className, "text-al-link hover:underline")}
        href={props.href}
        scroll={props.scroll}
        onClick={props.onClick}
        tabIndex={props.tabIndex}
      >
        {props.children}
      </Link>
    );
  }

  return (
    <button
      type="button"
      className={shell}
      {...accessibleProps}
      onClick={ariaDisabled ? undefined : props.onClick}
      tabIndex={props.tabIndex}
      disabled={props.disabled}
    >
      {props.children}
    </button>
  );
}
