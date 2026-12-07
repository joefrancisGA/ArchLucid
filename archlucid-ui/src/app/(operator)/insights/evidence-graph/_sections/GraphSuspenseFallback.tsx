import { cn } from "@/lib/utils";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

export function GraphSuspenseFallback() {
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();

  return (
    <OperatorPageContainer variant="dashboard">
      <OperatorLoadingNotice>
        <strong>{buyerPolishedShell ? "Loading evidence graph" : "Loading graph"}</strong>
        <p className={cn("mt-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
          {buyerPolishedShell
            ? "Collecting provenance links for this review — rich evidence may take a few extra seconds."
            : "Reading review id from the URL…"}
        </p>
      </OperatorLoadingNotice>
    </OperatorPageContainer>
  );
}
