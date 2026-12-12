import { SECURENOW_COLLECTION_AGENT_PATH } from "@/lib/product-line/securenow-collection-agent-route";

export const SECURENOW_FIRST_HOUR_COLLECTION_AGENT_NEXT_STEP_LINE =
  "When no successful collection run is stored, verify collection agent health before assuming cloud connections alone completed capture." as const;

export const SECURENOW_FIRST_HOUR_COLLECTION_AGENT_HREF = SECURENOW_COLLECTION_AGENT_PATH;

export const SECURENOW_FIRST_HOUR_COLLECTION_AGENT_LINK_LABEL = "Open collection agent" as const;