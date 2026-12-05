import Link from "next/link";

import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { SecureNowHomeStatusCard } from "@/lib/product-line/securenow-home-workspace-status";
import { cn } from "@/lib/utils";

export type SecureNowHomeWorkspaceStatusCardProps = {
  readonly card: SecureNowHomeStatusCard;
};

/** One trustworthy claim on SecureNow Home. The link is the destination; the body is the claim. */
export function SecureNowHomeWorkspaceStatusCard(
  props: SecureNowHomeWorkspaceStatusCardProps,
): React.JSX.Element {
  const card = props.card;

  return (
    <section
      aria-labelledby={card.headingId}
      className="space-y-2 rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950"
      data-testid={card.testId}
    >
      <h3 id={card.headingId} className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>
        {card.title}
      </h3>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>{card.body}</p>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
        <Link className={OPERATOR_LINK.inline} href={card.link.href} data-testid={`${card.testId}-link`}>
          {card.link.label}
        </Link>
      </p>
      {card.diagramLink !== null ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
          <Link
            className={OPERATOR_LINK.inline}
            href={card.diagramLink.href}
            data-testid="securenow-home-workspace-status-diagram"
          >
            {card.diagramLink.label}
          </Link>
        </p>
      ) : null}
    </section>
  );
}
