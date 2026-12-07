import { ARCHITECTURE_DRAFTS_LIST_LABEL } from "@/lib/architecture/architecture-workflow-labels";
import { OPERATOR_NAV_LINK_LABELS } from "@/lib/i18n";

/** Page chrome for `/architectures` — object-oriented architecture draft inventory. */
export const ARCHITECTURES_HUB_PAGE_TITLE = ARCHITECTURE_DRAFTS_LIST_LABEL;

export const ARCHITECTURES_HUB_PRIMARY_CONTENT_ID = "architectures-hub-primary-content" as const;

export const ARCHITECTURES_HUB_FIRST_VIEWPORT_ID = "architectures-hub-first-viewport" as const;

export const ARCHITECTURES_HUB_FIRST_VIEWPORT_TEST_ID = ARCHITECTURES_HUB_FIRST_VIEWPORT_ID;

export const ARCHITECTURES_HUB_SKIP_TARGET_ID = ARCHITECTURES_HUB_FIRST_VIEWPORT_ID;

export const ARCHITECTURES_HUB_SKIP_LINK_LABEL = "Skip to architecture drafts workspace" as const;

export const ARCHITECTURES_HUB_PAGE_SUBTITLE =
  "Saved architecture drafts for your account — sync across browsers where you sign in." as const;

export const ARCHITECTURES_HUB_PAGE_SUBTITLE_BUYER =
  "Guided mode: saved architecture drafts for your account — start a review when an architecture draft is ready for evidence intake." as const;

export function architecturesHubPageSubtitle(buyerPolishedShell: boolean): string {
  return buyerPolishedShell ? ARCHITECTURES_HUB_PAGE_SUBTITLE_BUYER : ARCHITECTURES_HUB_PAGE_SUBTITLE;
}

export const ARCHITECTURES_HUB_BREADCRUMB_PARENT_LABEL = OPERATOR_NAV_LINK_LABELS.home;

export const ARCHITECTURES_HUB_BREADCRUMB_PARENT_HREF = "/" as const;

export const ARCHITECTURES_HUB_CLAIM_HEADING = "Architecture draft inventory only";

export const ARCHITECTURES_HUB_LIST_SKELETON_STATUS = "Loading architecture drafts…";

export const ARCHITECTURES_HUB_FILTER_SEARCH_PLACEHOLDER = "Search architecture drafts" as const;

export const ARCHITECTURES_HUB_FILTER_ALL_LABEL = "All" as const;

export const ARCHITECTURES_HUB_FILTER_DRAFT_LABEL = "Architecture draft" as const;

export const ARCHITECTURES_HUB_FILTER_READY_LABEL = "Ready for review" as const;

export const ARCHITECTURES_HUB_FILTER_ARCHIVED_LABEL = "Archived" as const;

export const ARCHITECTURES_HUB_FILTER_NO_REVIEW_LABEL = "No review yet" as const;

export const ARCHITECTURES_HUB_SORT_UPDATED_DESC_LABEL = "Updated (newest)" as const;

export const ARCHITECTURES_HUB_SORT_UPDATED_ASC_LABEL = "Updated (oldest)" as const;

export const ARCHITECTURES_HUB_SORT_NAME_ASC_LABEL = "Name (A–Z)" as const;

export const ARCHITECTURES_HUB_SORT_NAME_DESC_LABEL = "Name (Z–A)" as const;

export const ARCHITECTURES_HUB_EMPTY_TITLE = "No architecture drafts yet" as const;

export const ARCHITECTURES_HUB_EMPTY_BODY =
  "Create an architecture draft here, then start an architecture review when it is ready." as const;

export const ARCHITECTURES_HUB_EMPTY_FILTER_TITLE = "No architecture drafts match your filters" as const;

export const ARCHITECTURES_HUB_EMPTY_FILTER_BODY =
  "Try clearing search or choosing a different filter." as const;

export const ARCHITECTURES_HUB_EMPTY_FILTER_CLEAR_SEARCH_ACTION = "Clear search" as const;

export const ARCHITECTURES_HUB_EMPTY_FILTER_RESET_FILTERS_ACTION = "Reset filters" as const;

export const ARCHITECTURES_HUB_LIST_LOADING_LABEL = "Loading architecture drafts…" as const;

export const ARCHITECTURE_CREATION_LOCAL_DRAFTS_LOADING_LABEL = "Loading saved architecture drafts…" as const;

export const ARCHITECTURES_HUB_TABLE_ACTIONS_COLUMN = "Actions" as const;

export const ARCHITECTURES_HUB_TABLE_DRAFT_COLUMN = "Architecture draft" as const;

export const ARCHITECTURES_HUB_TABLE_OWNER_COLUMN = "Owner" as const;

export const ARCHITECTURES_HUB_TABLE_REVIEW_COLUMN = "Review" as const;

export const ARCHITECTURES_HUB_TABLE_STATUS_COLUMN = "Status" as const;

export const ARCHITECTURES_HUB_TABLE_UPDATED_COLUMN = "Updated" as const;
