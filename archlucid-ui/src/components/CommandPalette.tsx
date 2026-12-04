"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { usePathname, useRouter } from "next/navigation";
import { useCallback, useEffect, useMemo, useRef, useState, type SetStateAction } from "react";

import { KeyboardShortcutBadge } from "@/components/KeyboardShortcutBadge";
import { Button } from "@/components/ui/button";
import {
  CommandDialog,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandSeparator,
} from "@/components/ui/command";
import {
  COMMAND_PALETTE_ARIA_KEYSHORTCUTS,
  commandPaletteOpenAriaLabel,
  isApplePlatformShortcutModifier,
} from "@/lib/keyboard-shortcut-display";
import { useNavCallerAuthorityRank, useOperatorNavAuthority } from "@/components/operator/OperatorNavAuthorityProvider";
import { getKeyboardEventDialog } from "@/lib/keyboard-event-scope";
import { useOperatorShellAuditRunId } from "@/hooks/useOperatorShellAuditRunId";
import { useEffectiveNavCommittedArchitectureReview } from "@/hooks/use-effective-nav-committed-architecture-review";
import { useRoleNavDensityExpanded } from "@/hooks/use-role-nav-density-expanded";
import { scopeOperatorShellHrefSet, scopeOperatorShellNavRows } from "@/lib/nav-audit-run-scope";
import { NAV_GROUPS } from "@/lib/nav-config";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { mergeContextualOnlyOperatorNavHrefsIntoVisibleSet } from "@/lib/nav-contextual-only-operator-paths";
import { listNavGroupsVisibleInOperatorShell } from "@/lib/nav-shell-visibility";
import { isArchLucidVendorStaffPrincipal } from "@/lib/vendor-staff-principal";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { productLineSkipsReviewLifecycleNavShaping } from "@/lib/product-line/filter-nav-groups-for-product-line";
import { isPathAllowedForProductLine } from "@/lib/product-line/product-line-path-access";
import {
  filterNavGroupsByRoleDensity,
  resolveRoleNavDensityPersona,
  visibleOperatorShellHrefSetFromNavRows,
} from "@/lib/role-shaped-nav-density";
import { applyPatternLibraryHrefSetGate, applyPatternLibraryNavGate } from "@/lib/apply-pattern-library-nav-gate";
import { usePatternLibraryNavVisible } from "@/hooks/use-pattern-library-nav-visible";
import { CommandPaletteRecentViewsGroup } from "@/components/usability/CommandPaletteRecentViewsGroup";
import { COMMAND_PALETTE_SIDEBAR_COMPACT_LINE } from "@/lib/vocabulary/command-palette-sidebar-vocabulary";
import { stampRouteReferrer } from "@/lib/operator/operator-navigation-referrer";
import {
  resolveShellHeaderSearchLabel,
  resolveShellHeaderSearchPlaceholder,
} from "@/lib/shell-header-search-label";
import {
  OPEN_COMMAND_PALETTE_EVENT,
  SHORTCUTS,
  type OpenCommandPaletteEventDetail,
} from "@/lib/shortcut-registry";
import { CommandPaletteActions } from "@/components/CommandPaletteActions";
import { CommandPaletteLockedNavGroup } from "@/components/CommandPaletteLockedNavGroup";
import { CommandPaletteArchitectureIdentitiesGroup } from "@/components/CommandPaletteArchitectureIdentitiesGroup";
import { consumePendingCommandPaletteOpen, registerCommandPaletteKeyboardOwner } from "@/lib/command-palette-open-intent";
import { CommandPaletteAdminNavGroups } from "@/components/CommandPaletteAdminNavGroups";
import { CommandPaletteCuratedTasks } from "@/components/CommandPaletteCuratedTasks";
import { CommandPaletteDemoActions } from "@/components/CommandPaletteDemoActions";
import { CommandPaletteDocumentationSearch } from "@/components/CommandPaletteDocumentationSearch";
import { CommandPaletteFindPageSearch } from "@/components/CommandPaletteFindPageSearch";
import { CommandPaletteReviewActions } from "@/components/CommandPaletteReviewActions";
import { RunIdQuickOpen } from "@/components/RunIdQuickOpen";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import { filterNavGroupsForWorkingProfessionalMode } from "@/lib/workspace-mode/working-mode-nav-filter";
import { filterWorkingPaletteNavHrefs } from "@/lib/filter-working-palette-nav-hrefs";
import {
  resolveGuidedPaletteLockedDestinations,
  shouldShowGuidedPaletteLockedDestinations,
} from "@/lib/usability/guided-palette-locked-destinations";
import { isWorkingWorkspaceMode } from "@/lib/workspace-mode/workspace-mode";
import {
  commandPaletteOverlayHrefFromSearch,
  parseCommandPaletteOpenFromSearch,
  parseCommandPaletteQueryFromSearch,
} from "@/lib/operator/command-palette-overlay-url";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";

/** Buyer-polished header search: route-aware label for the Ctrl+K command palette trigger. */
function buyerPolishedCommandPaletteLabel(pathname: string): string {
  return resolveShellHeaderSearchLabel(pathname);
}

function isEditableEventTarget(target: EventTarget | null): boolean {
  if (target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement) {
    return true;
  }

  return target instanceof HTMLElement && target.isContentEditable;
}

/**
 * True when this keypress should toggle the palette.
 *
 * The shortcut deliberately stays live while a text field has focus: the header search box is the
 * first place a reader hunting for the palette lands, and suppressing the shortcut there hid the
 * palette from exactly that person. The one exception is Apple platforms, where Ctrl+K inside a
 * field is the "kill to end of line" binding — there, only Cmd+K opens the palette.
 */
export function palettePressUsesPaletteModifier(
  event: Pick<KeyboardEvent, "ctrlKey" | "metaKey"> & Partial<Pick<KeyboardEvent, "altKey" | "shiftKey">>,
  target: EventTarget | null,
): boolean {
  if (event.ctrlKey === event.metaKey || event.altKey || event.shiftKey) {
    return false;
  }

  if (isEditableEventTarget(target) && isApplePlatformShortcutModifier()) {
    return event.metaKey;
  }

  return true;
}

function isPaletteToggleKey(event: KeyboardEvent): boolean {
  return !event.defaultPrevented && !event.isComposing && event.key?.toLowerCase() === "k"
    && palettePressUsesPaletteModifier(event, event.target);
}

/**
 * Ctrl+K command palette (metaKey+K on macOS): jump to operator pages surfaced in nav config.
 * Uses **`listNavGroupsVisibleInOperatorShell`** (tier → authority, omit empty groups) — same as sidebar and mobile drawer.
 * Optional run UUID quick-open is unchanged.
 */
export type CommandPaletteProps = {
  /** When false, only the dialog and keyboard shortcut are rendered (header uses GlobalSearchBar for the visible affordance). */
  readonly showTrigger?: boolean;
};

function readCommandPaletteOpenFromWindow(): boolean {
  if (typeof window === "undefined") {
    return false;
  }

  return parseCommandPaletteOpenFromSearch(
    new URLSearchParams(window.location.search).get("paletteOpen"),
  );
}

function readCommandPaletteQueryFromWindow(): string {
  if (typeof window === "undefined") {
    return "";
  }

  return parseCommandPaletteQueryFromSearch(new URLSearchParams(window.location.search).get("paletteQ"));
}

export function CommandPalette({ showTrigger = false }: CommandPaletteProps) {
  const router = useRouter();
  const pathname = usePathname() ?? "";
  const [open, setOpenState] = useState(false);
  const [paletteQuery, setPaletteQueryState] = useState("");
  const paletteInputRef = useRef<HTMLInputElement>(null);
  const openRef = useRef(open);
  openRef.current = open;
  const paletteQueryRef = useRef(paletteQuery);
  paletteQueryRef.current = paletteQuery;
  const auditRunId = useOperatorShellAuditRunId();
  // Tier disclosure retired: palette lists every authority-eligible href (same as sidebar).
  const callerAuthorityRank = useNavCallerAuthorityRank();
  const effectiveHasCommittedArchitectureReview = useEffectiveNavCommittedArchitectureReview();
  const { currentPrincipal } = useOperatorNavAuthority();
  const { showFullNav: roleNavDensityShowFullNav } = useRoleNavDensityExpanded();
  const roleNavDensityPersona = resolveRoleNavDensityPersona(currentPrincipal.roleClaimValues);
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const patternLibraryNavVisible = usePatternLibraryNavVisible();
  const { mode } = useWorkspaceMode();
  const workingMode = isWorkingWorkspaceMode(mode);
  const showVendorInternalNav = isArchLucidVendorStaffPrincipal(currentPrincipal);
  const { productLine, assignmentOverrides } = useProductLine();
  const skipReviewLifecycleNavShaping = productLineSkipsReviewLifecycleNavShaping(productLine);
  const committedForNav = skipReviewLifecycleNavShaping || effectiveHasCommittedArchitectureReview;
  const showFullNavForProduct = skipReviewLifecycleNavShaping || roleNavDensityShowFullNav;

  const visibleHrefs = useMemo(() => {
    const shellRows = applyPatternLibraryNavGate(
      scopeOperatorShellNavRows(
        listNavGroupsVisibleInOperatorShell(
          NAV_GROUPS,
          callerAuthorityRank,
          "all",
          committedForNav,
          false,
          {
            showVendorInternalNav,
            productLine,
            productLineAssignmentOverrides: assignmentOverrides,
          },
        ),
        auditRunId,
      ),
      patternLibraryNavVisible,
    );
    const densityFilteredRows = filterNavGroupsByRoleDensity(
      shellRows,
      roleNavDensityPersona,
      showFullNavForProduct,
    );
    const workingFilteredRows = workingMode
      ? filterNavGroupsForWorkingProfessionalMode(densityFilteredRows)
      : densityFilteredRows;

    const hrefSet = applyPatternLibraryHrefSetGate(
      mergeContextualOnlyOperatorNavHrefsIntoVisibleSet(
        scopeOperatorShellHrefSet(
          visibleOperatorShellHrefSetFromNavRows(workingFilteredRows),
          auditRunId,
        ),
        callerAuthorityRank,
      ),
      patternLibraryNavVisible,
    );

    return workingMode ? filterWorkingPaletteNavHrefs(hrefSet) : hrefSet;
  }, [
    assignmentOverrides,
    auditRunId,
    callerAuthorityRank,
    committedForNav,
    patternLibraryNavVisible,
    productLine,
    roleNavDensityPersona,
    roleNavDensityShowFullNav,
    showFullNavForProduct,
    showVendorInternalNav,
    workingMode,
  ]);

  const syncCommandPaletteToUrl = useCallback(
    (nextOpen: boolean, nextQuery: string) => {
      commitHrefIfChanged(
        commandPaletteOverlayHrefFromSearch(
          readWindowLocationSearch(),
          { open: nextOpen, query: nextOpen ? nextQuery : "" },
          pathname,
        ),
        { notify: false },
      );
    },
    [pathname],
  );

  const setOpen = useCallback(
    (value: SetStateAction<boolean>) => {
      const current = openRef.current;
      const next = typeof value === "function" ? value(current) : value;

      if (openRef.current === next) {
        return;
      }

      openRef.current = next;
      setOpenState(next);

      const nextQuery = next ? paletteQueryRef.current : "";

      if (!next && paletteQueryRef.current !== "") {
        paletteQueryRef.current = "";
        setPaletteQueryState("");
      }

      syncCommandPaletteToUrl(next, nextQuery);
    },
    [syncCommandPaletteToUrl],
  );

  const setPaletteQuery = useCallback(
    (value: SetStateAction<string>) => {
      const current = paletteQueryRef.current;
      const next = typeof value === "function" ? value(current) : value;

      if (paletteQueryRef.current === next) {
        return;
      }

      paletteQueryRef.current = next;
      setPaletteQueryState(next);

      if (openRef.current) {
        syncCommandPaletteToUrl(true, next);
      }
    },
    [syncCommandPaletteToUrl],
  );

  useEffect(() => {
    const syncCommandPaletteFromUrl = (): void => {
      const params = new URLSearchParams(window.location.search);
      const nextOpen = parseCommandPaletteOpenFromSearch(params.get("paletteOpen"));
      const nextQuery = parseCommandPaletteQueryFromSearch(params.get("paletteQ"));

      if (openRef.current !== nextOpen) {
        openRef.current = nextOpen;
        setOpenState(nextOpen);
      }

      if (paletteQueryRef.current !== nextQuery) {
        paletteQueryRef.current = nextQuery;
        setPaletteQueryState(nextQuery);
      }
    };

    syncCommandPaletteFromUrl();
    window.addEventListener("popstate", syncCommandPaletteFromUrl);

    return () => {
      window.removeEventListener("popstate", syncCommandPaletteFromUrl);
    };
  }, []);

  useEffect(() => {
    const pending = consumePendingCommandPaletteOpen();

    if (pending === null) {
      return;
    }

    const initialQuery = pending.initialQuery?.trim() ?? "";

    if (initialQuery.length > 0) {
      setPaletteQuery(initialQuery);
    }

    setOpen(true);
  }, [setOpen, setPaletteQuery]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.repeat || !isPaletteToggleKey(event)) {
        return;
      }

      const dialog = getKeyboardEventDialog(event.target);
      const ownDialog = getKeyboardEventDialog(paletteInputRef.current);
      if (dialog !== null && dialog !== ownDialog) {
        return;
      }

      event.preventDefault();
      setOpen((previous) => !previous);
    };

    window.addEventListener("keydown", onKeyDown);
    const unregister = registerCommandPaletteKeyboardOwner();

    return () => {
      window.removeEventListener("keydown", onKeyDown);
      unregister();
    };
  }, [setOpen]);

  useEffect(() => {
    const onOpenRequest = (event: Event): void => {
      consumePendingCommandPaletteOpen();
      const detail = (event as CustomEvent<OpenCommandPaletteEventDetail>).detail;
      const initialQuery = detail?.initialQuery?.trim() ?? "";

      if (initialQuery.length > 0) {
        setPaletteQuery(initialQuery);
      }

      setOpen(true);
    };

    window.addEventListener(OPEN_COMMAND_PALETTE_EVENT, onOpenRequest);

    return () => {
      window.removeEventListener(OPEN_COMMAND_PALETTE_EVENT, onOpenRequest);
    };
  }, [setOpen, setPaletteQuery]);

  const navigate = useCallback(
    (href: string) => {
      stampRouteReferrer("palette");
      setOpen(false);
      router.push(href);
    },
    [router, setOpen],
  );

  const polishedPaletteLabel = useMemo(() => buyerPolishedCommandPaletteLabel(pathname ?? ""), [pathname]);

  const polishedPalettePlaceholder = useMemo(() => {
    return resolveShellHeaderSearchPlaceholder(pathname ?? "", productLine);
  }, [pathname, productLine]);

  const guidedLockedDestinations = useMemo(() => {
    if (
      !shouldShowGuidedPaletteLockedDestinations({
        workingMode,
        hasCommittedArchitectureReview: committedForNav,
        showFullNav: showFullNavForProduct,
      })
    ) {
      return [];
    }

    return resolveGuidedPaletteLockedDestinations();
  }, [committedForNav, showFullNavForProduct, workingMode]);

  return (
    <>
      {showTrigger ? (
        <Button
          type="button"
          variant="outline"
          size="sm"
          className={
            buyerPolishedShell
              ? "h-8 gap-1.5 border-neutral-300 bg-white px-2.5 text-neutral-800 shadow-sm hover:bg-neutral-50 dark:border-neutral-600 dark:bg-neutral-900 dark:text-neutral-100 dark:hover:bg-neutral-800"
              : "h-8 gap-1.5 border-dashed border-neutral-400 bg-neutral-50/90 px-2.5 font-mono tracking-tight text-neutral-800 shadow-sm hover:bg-neutral-100 dark:border-neutral-600 dark:bg-neutral-900/80 dark:text-neutral-100 dark:hover:bg-neutral-800"
          }
          aria-label={
            buyerPolishedShell
              ? commandPaletteOpenAriaLabel(polishedPaletteLabel)
              : commandPaletteOpenAriaLabel("Open command palette")
          }
          aria-keyshortcuts={COMMAND_PALETTE_ARIA_KEYSHORTCUTS}
          onClick={() => {
            setOpen(true);
          }}
        >
          {buyerPolishedShell ? (
            <>
              <span className="truncate">{polishedPaletteLabel}</span>
              <KeyboardShortcutBadge className="shrink-0" />
            </>
          ) : (
            <>
              <KeyboardShortcutBadge />
              <span>Search</span>
            </>
          )}
        </Button>
      ) : null}
      <CommandDialog
        open={open}
        onOpenChange={setOpen}
        searchValue={paletteQuery}
        onSearchValueChange={setPaletteQuery}
      >
        <CommandInput
          ref={paletteInputRef}
          onKeyDown={(event) => {
            // cmdk also binds Ctrl+K for list movement. The focused input handles the
            // palette toggle before cmdk or the window listener sees the event.
            if (isPaletteToggleKey(event.nativeEvent)) {
              event.preventDefault();
              if (!event.repeat) setOpen(false);
            }
          }}
          placeholder={
            buyerPolishedShell || productLine === "security"
              ? polishedPalettePlaceholder
              : "Search pages or paste a review ID…"
          }
        />
        <CommandList>
          <RunIdQuickOpen onNavigate={navigate} allowRunIdPaste={!buyerPolishedShell} />
          <CommandPaletteActions
            paletteOpen={open}
            pathname={pathname ?? "/"}
            workingMode={workingMode}
            visibleNavHrefs={visibleHrefs}
            onNavigate={navigate}
            onClose={() => {
              setOpen(false);
            }}
          />
          <CommandPaletteArchitectureIdentitiesGroup enabled={workingMode} onNavigate={navigate} />
          <CommandPaletteReviewActions runId={auditRunId} onNavigate={navigate} />
          <CommandPaletteRecentViewsGroup onNavigate={navigate} />
          <CommandPaletteFindPageSearch
            visibleHrefs={visibleHrefs}
            lockedDestinations={guidedLockedDestinations}
            onNavigate={navigate}
          />
          <CommandPaletteDocumentationSearch buyerPolishedShell={buyerPolishedShell} onNavigate={navigate} />
          <CommandPaletteDemoActions onNavigate={navigate} onClose={() => setOpen(false)} />
          <CommandPaletteCuratedTasks
            visibleHrefs={visibleHrefs}
            buyerPolishedShell={buyerPolishedShell}
            auditRunId={auditRunId}
            onNavigate={navigate}
          />
          <CommandPaletteLockedNavGroup destinations={guidedLockedDestinations} />
          <CommandEmpty>
            {buyerPolishedShell ? (
              <>
                <p className="m-0">{COMMAND_PALETTE_SIDEBAR_COMPACT_LINE}</p>
                <p className="m-0 mt-2">No matching page. Try another search.</p>
              </>
            ) : (
              <>
                <p className="m-0">{COMMAND_PALETTE_SIDEBAR_COMPACT_LINE}</p>
                <p className="m-0 mt-2">No matching pages. Try another search or paste a review ID.</p>
              </>
            )}
          </CommandEmpty>
          <CommandPaletteAdminNavGroups
            callerAuthorityRank={callerAuthorityRank}
            hasCommittedArchitectureReview={committedForNav}
            auditRunId={auditRunId}
            patternLibraryNavVisible={patternLibraryNavVisible}
            roleNavDensityPersona={roleNavDensityPersona}
            roleNavDensityShowFullNav={showFullNavForProduct}
            showVendorInternalNav={showVendorInternalNav}
            productLine={productLine}
            productLineAssignmentOverrides={assignmentOverrides}
            workingMode={workingMode}
            onNavigate={navigate}
          />
          {buyerPolishedShell ? null : (
            <>
              <CommandSeparator />
              <CommandGroup heading="Keyboard shortcuts (navigation)">
                {SHORTCUTS.filter((entry) => {
                  if (entry.route === undefined || entry.route === "") {
                    return false;
                  }

                  if (!visibleHrefs.has(entry.route)) {
                    return false;
                  }

                  return isPathAllowedForProductLine(entry.route, productLine, {
                    assignmentOverrides,
                  });
                }).map((entry) => (
                  <CommandItem
                    key={entry.key}
                    value={`${entry.label} ${entry.key}`}
                    onSelect={() => {
                      if (entry.route) {
                        navigate(entry.route);
                      }
                    }}
                  >
                    {entry.label}{" "}
                    <span className={cn("ml-1 text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>({entry.key})</span>
                  </CommandItem>
                ))}
              </CommandGroup>
            </>
          )}
        </CommandList>
      </CommandDialog>
    </>
  );
}
