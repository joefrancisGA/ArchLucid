import { StatusTag } from "@/components/ui/status-tag";
import { azureAiWorkloadKindLabel } from "@/lib/product-line/azure-ai-workload-display";
import type { AzureAiWorkloadKindWireName } from "@/lib/product-line/azure-ai-workload-classifier";

type AzureAiWorkloadStatusTagProps = {
  readonly aiWorkloadKind: AzureAiWorkloadKindWireName;
  readonly dataTestId?: string;
};

export function AzureAiWorkloadStatusTag(props: AzureAiWorkloadStatusTagProps) {
  const label = azureAiWorkloadKindLabel(props.aiWorkloadKind) ?? "AI workload";

  return (
    <StatusTag
      kind="ready"
      label={label}
      data-testid={props.dataTestId ?? "azure-ai-workload-status-tag"}
    />
  );
}