import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { IMPROVEMENT_PLANNING_LOAD_FAILURE_NOT_EMPTY_CATALOG_LINE } from "@/lib/planning/improvement-planning-load-not-empty-plans-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { Button } from "@/components/ui/button";

export type PlanningLoadFailurePanelProps = {
  readonly failure: ApiLoadFailureState;
  readonly retryLabel: string;
  readonly testId: string;
  readonly retryTestId: string;
  readonly retryDisabled?: boolean;
  readonly onRetry: () => void;
};

/** Shared load-failure callout with explicit retry for improvement planning. */
export function PlanningLoadFailurePanel(props: PlanningLoadFailurePanelProps): React.JSX.Element {
  return (
    <div className="space-y-3" role="alert" data-testid={props.testId}>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="improvement-planning-load-not-empty-catalog">
        {IMPROVEMENT_PLANNING_LOAD_FAILURE_NOT_EMPTY_CATALOG_LINE}
      </p>
      <OperatorApiProblem failure={props.failure} />
      <Button
        type="button"
        variant="outline"
        size="sm"
        data-testid={props.retryTestId}
        disabled={props.retryDisabled === true}
        onClick={() => {
          props.onRetry();
        }}
      >
        {props.retryLabel}
      </Button>
    </div>
  );
}
