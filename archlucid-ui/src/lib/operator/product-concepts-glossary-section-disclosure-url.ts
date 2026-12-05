import {
  buildOperatorHrefFromSearch,
  operatorBooleanDisclosureHrefFromSearch,
} from "@/lib/operator/operator-url-href-from-search";
export const PRODUCT_CONCEPTS_GLOSSARY_SECTION_OPEN_PARAM = "productConceptsGlossarySectionOpen";

export function parseProductConceptsGlossarySectionOpenFromSearch(raw: string | null | undefined): boolean {
  if (raw === null || raw === undefined) {
    return false;
  }

  const trimmed = raw.trim().toLowerCase();

  return trimmed === "1" || trimmed === "true";
}

export function productConceptsGlossarySectionDisclosureHrefFromSearch(
  currentSearch: string,
  open: boolean,
  pathname: string,
  defaultOpen = false,
): string {
  if (!open && defaultOpen) {
    return buildOperatorHrefFromSearch(currentSearch, pathname, {
      selectionSwitch: { kind: "disclosure-only" },
      mutate: (params) => params.set(PRODUCT_CONCEPTS_GLOSSARY_SECTION_OPEN_PARAM, "0"),
    });
  }

  return operatorBooleanDisclosureHrefFromSearch(currentSearch, open, pathname, PRODUCT_CONCEPTS_GLOSSARY_SECTION_OPEN_PARAM);
}
