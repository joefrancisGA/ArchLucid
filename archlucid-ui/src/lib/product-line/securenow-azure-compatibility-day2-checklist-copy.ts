import { SECURENOW_READER_SCOPE_WORKBENCH_HREF, SECURENOW_READER_SCOPE_WORKBENCH_LINK_LABEL } from "@/lib/product-line/securenow-reader-scope-workbench-copy";

/** Day-2 Azure SaaS deployment readiness — daily SecureNow value still depends on reader-scoped capture. */
export const SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_INTRO =
  "Day-2 Azure compatibility checklist: the hosted SaaS wires OpenAI, Search, and Key Vault; daily SecureNow value still depends on reader-scoped inventory capture in subscriptions you configure." as const;

export const SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_ITEMS = [
  "Confirm Entra app registration, workload RBAC, and owner tfvars for your deployment slice.",
  "Complete reader-scoped capture or a validated extract upload — upload acceptance is not evaluation complete.",
  "Align subscription scope with the capture you will cite in findings, path inspect, and exports.",
] as const;

export const SECURENOW_AZURE_COMPATIBILITY_DAY2_PRIMARY_CTA_HREF = SECURENOW_READER_SCOPE_WORKBENCH_HREF;

export const SECURENOW_AZURE_COMPATIBILITY_DAY2_PRIMARY_CTA_LABEL = SECURENOW_READER_SCOPE_WORKBENCH_LINK_LABEL;