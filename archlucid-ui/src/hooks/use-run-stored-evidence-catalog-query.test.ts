import { describe, expect, it, vi } from "vitest";

import { CUSTOMER_INTAKE_SAMPLE_RUN_ID } from "@/lib/samples/customer-intake-modernization/definition";

import { runStoredEvidenceCatalogQueryKey } from "./use-run-stored-evidence-catalog-query";

vi.mock("@tanstack/react-query", () => ({
  useQuery: vi.fn(),
}));

import { useQuery } from "@tanstack/react-query";

import { useRunStoredEvidenceCatalogQuery } from "./use-run-stored-evidence-catalog-query";

describe("useRunStoredEvidenceCatalogQuery", () => {
  it("does not enable the live catalog query for curated showcase slugs", () => {
    vi.mocked(useQuery).mockReturnValue({
      data: undefined,
      isLoading: false,
      isError: false,
    } as ReturnType<typeof useQuery>);

    useRunStoredEvidenceCatalogQuery(CUSTOMER_INTAKE_SAMPLE_RUN_ID);

    expect(useQuery).toHaveBeenCalledWith(
      expect.objectContaining({
        enabled: false,
        queryKey: runStoredEvidenceCatalogQueryKey(CUSTOMER_INTAKE_SAMPLE_RUN_ID),
      }),
    );
  });
});