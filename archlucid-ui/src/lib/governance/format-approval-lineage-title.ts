import { graphemePrefix } from "@/lib/unicode-text-boundaries";

export function formatApprovalLineageTitle(requestComment: string | null | undefined): string {
  const approvalTitle = (requestComment ?? "").trim();

  if (approvalTitle.length === 0) {
    return "Approval request";
  }

  if (approvalTitle.length > 80) {
    return `${graphemePrefix(approvalTitle, 77)}…`;
  }

  return approvalTitle;
}
