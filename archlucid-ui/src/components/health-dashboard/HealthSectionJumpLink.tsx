"use client";

import { useState } from "react";

import { cn } from "@/lib/utils";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

export type HealthSectionJumpLinkProps = {
  readonly targetId: string;
  readonly children: string;
  readonly className?: string;
  readonly testId?: string;
};

/**
 * Same-page jump to an already-rendered health section. Anchor semantics (not a button)
 * per the accessibility baseline; focus follows the scroll so keyboard users land there too.
 */
export function HealthSectionJumpLink(props: HealthSectionJumpLinkProps): React.JSX.Element {
  const [missingTargetMessage, setMissingTargetMessage] = useState<string | null>(null);

  return (
    <>
      {missingTargetMessage !== null ? (
        <p
          role="alert"
          className={cn("m-0 text-rose-800 dark:text-rose-200", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="health-section-jump-missing-target"
        >
          {missingTargetMessage}
        </p>
      ) : null}
      <a
        href={`#${props.targetId}`}
        className={cn(OPERATOR_LINK.nav, props.className)}
        data-testid={props.testId}
        onClick={(event) => {
          const target = document.getElementById(props.targetId);

          if (target === null) {
            event.preventDefault();
            setMissingTargetMessage(`Section "${props.targetId}" is not available on this page yet.`);

            return;
          }

          setMissingTargetMessage(null);
          event.preventDefault();
          target.scrollIntoView({ behavior: "smooth", block: "start" });
          target.focus({ preventScroll: true });
        }}
      >
        {props.children}
      </a>
    </>
  );
}