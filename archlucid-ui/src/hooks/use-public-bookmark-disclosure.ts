"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useState, type MouseEventHandler } from "react";

type PublicBookmarkDisclosureOptions = {
  readonly fallbackPathname: string;
  readonly paramName: string;
  readonly parseOpen: (value: string | null) => boolean;
  readonly disclosureHref: (search: string, open: boolean, pathname: string) => string;
};

/** Bind to a native details/summary pair without writing navigation during URL restoration. */
export function usePublicBookmarkDisclosure({
  fallbackPathname,
  paramName,
  parseOpen,
  disclosureHref,
}: PublicBookmarkDisclosureOptions): {
  readonly open: boolean;
  readonly onSummaryClick: MouseEventHandler<HTMLElement>;
} {
  const router = useRouter();
  const pathname = usePathname() ?? fallbackPathname;
  const search = useSearchParams();
  const openParam = search.get(paramName);
  const [open, setOpen] = useState(() => parseOpen(openParam));

  useEffect(() => {
    setOpen(parseOpen(openParam));
  }, [openParam, parseOpen]);

  const onSummaryClick = useCallback<MouseEventHandler<HTMLElement>>((event) => {
    if (event.defaultPrevented) {
      return;
    }

    event.preventDefault();
    const next = !open;
    setOpen(next);
    const href = disclosureHref(search.toString(), next, pathname);

    // Compose safely to avoid double-hash URLs if `disclosureHref` ever includes a fragment.
    const url = new URL(href, window.location.href);
    url.hash = window.location.hash;
    router.replace(url.pathname + url.search + url.hash, { scroll: false });
  }, [disclosureHref, open, pathname, router, search]);

  return { open, onSummaryClick };
}
