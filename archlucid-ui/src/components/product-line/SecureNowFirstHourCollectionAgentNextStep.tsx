import Link from "next/link";

import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  SECURENOW_FIRST_HOUR_COLLECTION_AGENT_HREF,
  SECURENOW_FIRST_HOUR_COLLECTION_AGENT_LINK_LABEL,
  SECURENOW_FIRST_HOUR_COLLECTION_AGENT_NEXT_STEP_LINE,
} from "@/lib/product-line/securenow-first-hour-collection-agent-next-step-copy";
import { cn } from "@/lib/utils";

export function SecureNowFirstHourCollectionAgentNextStep(): React.JSX.Element {
  return (
    <p
      className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
      data-testid="securenow-first-hour-collection-agent-next-step"
    >
      {SECURENOW_FIRST_HOUR_COLLECTION_AGENT_NEXT_STEP_LINE}{" "}
      <Link className={OPERATOR_LINK.inline} href={SECURENOW_FIRST_HOUR_COLLECTION_AGENT_HREF}>
        {SECURENOW_FIRST_HOUR_COLLECTION_AGENT_LINK_LABEL}
      </Link>
    </p>
  );
}