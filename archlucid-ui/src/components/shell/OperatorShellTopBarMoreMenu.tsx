"use client";

import { MoreHorizontal } from "lucide-react";
import { usePathname } from "next/navigation";
import {
  useCallback,
  useEffect,
  useRef,
  useState,
  type ReactNode,
  type SetStateAction,
} from "react";

import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  parseShellTopBarMoreOpenFromSearch,
  shellTopBarMoreMenuHrefFromSearch,
} from "@/lib/operator/shell-top-bar-more-menu-url";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import { cn } from "@/lib/utils";

export const OPERATOR_SHELL_TOP_BAR_MORE_ARIA_LABEL = "More shell tools";

type OperatorShellTopBarMoreMenuProps = {
  readonly children: ReactNode;
};

/**
 * Portaled overflow for eval-only secondary top-bar tools (authority theme toggle)
 * so the sticky header stays a single row. Help stays freestanding; the AI budget
 * pill (warn/critical only) also stays freestanding — do not park them here.
 */
export function OperatorShellTopBarMoreMenu(props: OperatorShellTopBarMoreMenuProps): React.JSX.Element {
  const pathname = usePathname() ?? "/";
  const [open, setOpenState] = useState(() =>
    parseShellTopBarMoreOpenFromSearch(null),
  );
  const openRef = useRef(open);

  openRef.current = open;

  const syncShellMoreOpenToUrl = useCallback(
    (menuOpen: boolean) => {
      commitHrefIfChanged(
        shellTopBarMoreMenuHrefFromSearch(readWindowLocationSearch(), menuOpen, pathname),
        { notify: false },
      );
    },
    [pathname],
  );

  const setOpen = useCallback(
    (value: SetStateAction<boolean>) => {
      const current = openRef.current;
      const next = typeof value === "function" ? value(current) : value;

      if (current === next) {
        return;
      }

      openRef.current = next;
      setOpenState(next);
      syncShellMoreOpenToUrl(next);
    },
    [syncShellMoreOpenToUrl],
  );

  useEffect(() => {
    const syncShellMoreOpenFromUrl = (): void => {
      const next = parseShellTopBarMoreOpenFromSearch(
        new URLSearchParams(window.location.search).get("shellMoreOpen"),
      );

      if (openRef.current === next) {
        return;
      }

      openRef.current = next;
      setOpenState(next);
    };

    syncShellMoreOpenFromUrl();
    window.addEventListener("popstate", syncShellMoreOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncShellMoreOpenFromUrl);
    };
  }, []);

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="inline-flex h-7 w-7 items-center justify-center p-0"
          data-testid="operator-shell-topbar-more-trigger"
          aria-label={OPERATOR_SHELL_TOP_BAR_MORE_ARIA_LABEL}
        >
          <MoreHorizontal className="size-[18px]" aria-hidden />
          <span className={cn("sr-only", OPERATOR_TYPOGRAPHY.helper)}>More</span>
        </Button>
      </PopoverTrigger>
      <PopoverContent
        data-testid="operator-shell-topbar-more-menu"
        aria-label={OPERATOR_SHELL_TOP_BAR_MORE_ARIA_LABEL}
        collisionPadding={16}
        className="z-[100] flex w-[220px] min-w-0 flex-col gap-2 p-2"
      >
        {props.children}
      </PopoverContent>
    </Popover>
  );
}
