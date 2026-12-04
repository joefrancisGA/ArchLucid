import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { StatusTag } from "@/components/ui/status-tag";
import { describeTemporalConclusionHold } from "@/lib/findings/finding-temporal-conclusion-hold";
import type { FindingInspectPayload } from "@/types/finding-inspect";

type Props = {
  readonly payload: FindingInspectPayload;
  readonly backHref: string;
};

/** Raw evidence remains available for review without promoting the held finding as verified. */
export function FindingTemporalConclusionHoldView({ payload, backHref }: Props) {
  return (
    <OperatorPageContainer variant="dashboard" className="space-y-4">
      <OperatorPageHeader title="Finding needs review" headingLevel="h1" navHref={backHref} />
      <section aria-label="Evidence timing">
        <StatusTag kind="needs-attention" label="Insufficient evidence" />
        <p>{describeTemporalConclusionHold(payload.temporalConclusionHold)}</p>
        <p>This finding does not confirm exposure or establish that it is absent.</p>
      </section>
      {payload.evidence.length > 0 ? (
        <details>
          <summary>Review retained evidence references</summary>
          <ul className="list-disc ps-6">
            {payload.evidence.map((item, index) => (
              <li key={index}>
                {[item.artifactId, item.lineRange, item.excerpt].filter(Boolean).join(" · ") ||
                  "Evidence reference details were not stored."}
              </li>
            ))}
          </ul>
        </details>
      ) : null}
    </OperatorPageContainer>
  );
}
