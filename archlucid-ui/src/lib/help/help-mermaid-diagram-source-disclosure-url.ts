import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const HELP_MERMAID_DIAGRAM_SOURCE_KEY_PARAM = "helpMermaidDiagramSourceKey";

export function parseHelpMermaidDiagramSourceKeyMatchesSearch(
  raw: string | null | undefined,
  diagramSourceKey: string,
): boolean {
  if (raw === null || raw === undefined) {
    return false;
  }

  const trimmed = raw.trim();
  const key = diagramSourceKey.trim();

  return trimmed.length > 0 && key.length > 0 && trimmed === key;
}

export function helpMermaidDiagramSourceDisclosureHrefFromSearch(
  currentSearch: string,
  open: boolean,
  pathname: string,
  diagramSourceKey: string,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
      const key = diagramSourceKey.trim();

      if (!open || key.length === 0) {
        params.delete(HELP_MERMAID_DIAGRAM_SOURCE_KEY_PARAM);
      } else {
        params.set(HELP_MERMAID_DIAGRAM_SOURCE_KEY_PARAM, key);
      }
    },
  });
}