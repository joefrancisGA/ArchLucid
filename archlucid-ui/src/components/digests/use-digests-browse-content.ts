"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { useArchitectureDigestsBrowseQuery } from "@/hooks/use-architecture-digests-browse-query";
import { useDigestDeliveryAttemptsBatchQuery } from "@/hooks/use-digest-delivery-attempts-batch-query";
import {
  buildDigestSetupChecklistItems,
  digestSetupHasIncompleteActionableStep,
  type DigestSetupChecklistItem,
} from "@/lib/digest-setup-gap-actions";
import { digestIdFromLocationHash, digestRowElementId } from "@/lib/digests-browse-deep-link";
import {
  resolveContinueLastDigestBrowse,
  writeDigestBrowseLastViewedId,
} from "@/lib/resolve-continue-last-digest-browse";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { getArchitectureDigest, listDigestDeliveryAttempts } from "@/lib/api";
import type { ArchitectureDigest } from "@/types/advisory-scheduling";
import type { DigestDeliveryAttempt } from "@/types/digest-subscriptions";
import type { WeeklyDigestHealthDto } from "@/types/operate-rhythm";
import {
  DIGESTS_BROWSE_PREVIEW_PARAM,
  digestsBrowsePreviewHrefFromSearch,
  parseDigestsBrowsePreviewOpenFromSearch,
} from "@/lib/digests/digests-browse-preview-url";
import {
  digestsBrowseDigestHrefFromSearch,
  parseDigestsBrowseDigestIdFromSearch,
  DIGESTS_BROWSE_DIGEST_PARAM,
} from "@/lib/digests/digests-browse-digest-url";
import { DIGESTS_HUB_PATH } from "@/lib/digests-route-paths";

const EMPTY_DIGESTS: ArchitectureDigest[] = [];

export type UseDigestsBrowseContentOptions = {
  readonly refreshToken?: number;
  readonly onLoaded?: () => void;
  readonly healthSnap?: WeeklyDigestHealthDto | null;
  readonly scopedRunId?: string | null;
};

export type UseDigestsBrowseContentResult = {
  readonly digests: readonly ArchitectureDigest[];
  readonly rowAttempts: Record<string, DigestDeliveryAttempt[]>;
  readonly selected: ArchitectureDigest | null;
  readonly deliveryAttempts: DigestDeliveryAttempt[];
  readonly detailFailure: ApiLoadFailureState | null;
  readonly previewOpen: boolean;
  readonly setPreviewOpen: (open: boolean) => void;
  readonly detailPanelRef: React.RefObject<HTMLElement | null>;
  readonly loading: boolean;
  readonly failure: ApiLoadFailureState | null;
  readonly selectDigest: (digestId: string) => Promise<void>;
  readonly setupChecklist: readonly DigestSetupChecklistItem[] | null;
  readonly setupIncomplete: boolean;
  readonly showEmptyComposition: boolean;
  readonly continueLastDigest: ReturnType<typeof resolveContinueLastDigestBrowse>;
  readonly openContinueLastDigest: (digestId: string) => void;
};

export function useDigestsBrowseContent(
  options: UseDigestsBrowseContentOptions = {},
): UseDigestsBrowseContentResult {
  const { refreshToken = 0, onLoaded, healthSnap = null } = options;
  const router = useRouter();
  const pathname = usePathname() ?? DIGESTS_HUB_PATH;
  const searchParams = useSearchParams();
  const urlPreviewOpen = parseDigestsBrowsePreviewOpenFromSearch(searchParams.get(DIGESTS_BROWSE_PREVIEW_PARAM));
  const urlDigestId = parseDigestsBrowseDigestIdFromSearch(searchParams.get(DIGESTS_BROWSE_DIGEST_PARAM));
  const digestsQuery = useArchitectureDigestsBrowseQuery(40);
  const scopedRunId = (options.scopedRunId ?? "").trim().toLowerCase();
  const recentDigests = digestsQuery.data ?? EMPTY_DIGESTS;
  const digests = useMemo(
    () =>
      scopedRunId.length === 0
        ? recentDigests
        : recentDigests.filter((digest) => digest.runId?.trim().toLowerCase() === scopedRunId),
    [recentDigests, scopedRunId],
  );
  const digestIds = useMemo(() => digests.map((digest) => digest.digestId), [digests]);
  const rowAttemptsQuery = useDigestDeliveryAttemptsBatchQuery(digestIds, {
    enabled: digests.length > 0,
  });
  const rowAttempts = rowAttemptsQuery.data ?? {};
  const [selected, setSelected] = useState<ArchitectureDigest | null>(null);
  const [deliveryAttempts, setDeliveryAttempts] = useState<DigestDeliveryAttempt[]>([]);
  const [detailFailure, setDetailFailure] = useState<ApiLoadFailureState | null>(null);
  const [previewOpen, setPreviewOpenState] = useState(urlPreviewOpen);
  const detailPanelRef = useRef<HTMLElement | null>(null);
  const detailRequestVersion = useRef(0);
  const detailRequest = useRef<{ digestId: string; promise: Promise<void> } | null>(null);
  const selectedInScope =
    scopedRunId.length === 0 || selected?.runId?.trim().toLowerCase() === scopedRunId ? selected : null;
  const loading = digestsQuery.isLoading;
  const failure =
    detailFailure ??
    (digestsQuery.isError ? toApiLoadFailure(digestsQuery.error) : null);

  const setPreviewOpen = useCallback(
    (open: boolean) => {
      setPreviewOpenState(open);
      const params = new URLSearchParams(searchParams.toString());
      const digestId = detailRequest.current?.digestId;

      if (digestId !== undefined) {
        params.set(DIGESTS_BROWSE_DIGEST_PARAM, digestId);
      }

      router.replace(digestsBrowsePreviewHrefFromSearch(params.toString(), open, pathname), { scroll: false });
    },
    [pathname, router, searchParams],
  );

  useEffect(() => {
    setPreviewOpenState(urlPreviewOpen);
  }, [urlPreviewOpen, urlDigestId]);

  const loadDigest = useCallback((digestId: string): Promise<void> => {
    if (detailRequest.current?.digestId === digestId) {
      return detailRequest.current.promise;
    }

    const requestVersion = ++detailRequestVersion.current;
    setDetailFailure(null);
    writeDigestBrowseLastViewedId(digestId);

    const promise = (async () => {
      try {
        const full = await getArchitectureDigest(digestId);
        if (requestVersion !== detailRequestVersion.current) {
          return;
        }

        setSelected(full);
        setDeliveryAttempts([]);
        const attempts = await listDigestDeliveryAttempts(digestId);
        if (requestVersion === detailRequestVersion.current) {
          setDeliveryAttempts(attempts);
        }
      } catch (e) {
        if (requestVersion === detailRequestVersion.current) {
          detailRequest.current = null;
          setDetailFailure(toApiLoadFailure(e));
        }
      }
    })();

    detailRequest.current = { digestId, promise };
    return promise;
  }, []);

  const selectDigest = useCallback((digestId: string): Promise<void> => {
    const params = new URLSearchParams(searchParams.toString());
    params.delete(DIGESTS_BROWSE_PREVIEW_PARAM);
    setPreviewOpenState(true);
    router.replace(digestsBrowseDigestHrefFromSearch(params.toString(), digestId, pathname), { scroll: false });
    return loadDigest(digestId);
  }, [loadDigest, pathname, router, searchParams]);

  useEffect(() => {
    if (!digestsQuery.isFetched) {
      return;
    }

    onLoaded?.();
  }, [digestsQuery.isFetched, onLoaded]);

  useEffect(() => {
    if (refreshToken === 0) {
      return;
    }

    void digestsQuery.refetch();
  }, [refreshToken, digestsQuery.refetch]);

  useEffect(() => {
    detailRequestVersion.current += 1;
    detailRequest.current = null;
    setSelected(null);
    setDeliveryAttempts([]);
    setDetailFailure(null);
  }, [refreshToken, scopedRunId]);

  /**
   * Honors `/digests?tab=get-started#digest-{id}` from the hub Preview action and
   * schedule links (TB-1501). A query restoration reads the digest without rewriting the URL.
   */
  useEffect(() => {
    if (digests.length === 0) {
      return;
    }

    const matchFromQuery = digests.find((digest) => digest.digestId === urlDigestId);

    function selectFromHash(): void {
      const hashDigestId: string | null = digestIdFromLocationHash(window.location.hash);

      if (hashDigestId === null) {
        return;
      }

      const match: ArchitectureDigest | undefined = digests.find(
        (digest) => digest.digestId === hashDigestId,
      );

      if (match === undefined) {
        return;
      }

      void selectDigest(match.digestId).then(() => {
        detailPanelRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });
      });
    }

    if (matchFromQuery !== undefined) {
      void loadDigest(matchFromQuery.digestId).then(() => {
        detailPanelRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });
      });
    } else {
      selectFromHash();
    }
    window.addEventListener("hashchange", selectFromHash);

    return () => window.removeEventListener("hashchange", selectFromHash);
  }, [digests, loadDigest, refreshToken, selectDigest, urlDigestId]);

  const setupChecklist: readonly DigestSetupChecklistItem[] | null =
    healthSnap !== null ? buildDigestSetupChecklistItems(healthSnap, digests.length > 0) : null;
  const setupIncomplete: boolean =
    setupChecklist !== null ? digestSetupHasIncompleteActionableStep(setupChecklist) : false;
  const showEmptyComposition: boolean = !loading && digests.length === 0 && failure === null;
  const continueLastDigest = useMemo(() => resolveContinueLastDigestBrowse(digests), [digests]);

  const openContinueLastDigest = useCallback(
    (digestId: string) => {
      const row = document.getElementById(digestRowElementId(digestId));

      if (row !== null) {
        row.scrollIntoView({ behavior: "smooth", block: "center" });
      }

      void selectDigest(digestId).then(() => {
        detailPanelRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });
      });
    },
    [selectDigest],
  );

  return {
    digests,
    rowAttempts,
    selected: selectedInScope,
    deliveryAttempts: selectedInScope === null ? [] : deliveryAttempts,
    detailFailure,
    previewOpen,
    setPreviewOpen,
    detailPanelRef,
    loading,
    failure,
    selectDigest,
    setupChecklist,
    setupIncomplete,
    showEmptyComposition,
    continueLastDigest,
    openContinueLastDigest,
  };
}
