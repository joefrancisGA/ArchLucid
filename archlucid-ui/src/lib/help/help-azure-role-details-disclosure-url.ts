import { AZURE_CLOUD_CONNECTION_ROLE_ROWS } from "@/lib/azure-cloud-connection-permissions-manifest";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const HELP_AZURE_ROLE_DETAILS_KEY_PARAM = "helpAzureRoleDetailsKey";

const AZURE_CLOUD_CONNECTION_ROLE_DETAIL_KEYS = new Set(
  AZURE_CLOUD_CONNECTION_ROLE_ROWS.map((row) => row.azureRole),
);

export function parseHelpAzureRoleDetailsKeyFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  const trimmed = raw.trim();

  if (trimmed.length === 0 || !AZURE_CLOUD_CONNECTION_ROLE_DETAIL_KEYS.has(trimmed)) {
    return "";
  }

  return trimmed;
}

export function helpAzureRoleDetailsDisclosureHrefFromSearch(
  currentSearch: string,
  roleKey: string | null,
  pathname: string,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
      const trimmed = parseHelpAzureRoleDetailsKeyFromSearch(roleKey);

      if (trimmed.length === 0) {
        params.delete(HELP_AZURE_ROLE_DETAILS_KEY_PARAM);
      } else {
        params.set(HELP_AZURE_ROLE_DETAILS_KEY_PARAM, trimmed);
      }
    },
  });
}