"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { DevTestingQuickJumpLinks } from "@/components/dev-testing/DevTestingQuickJumpLinks";
import { DevTestingResetDatabaseButton } from "@/components/dev-testing/DevTestingResetDatabaseButton";
import { useDevTestingQuickJumpSnapshot } from "@/components/dev-testing/use-dev-testing-quick-jump-snapshot";
import { useOperatorHomeWorkspaceActivity } from "@/components/operator-home/operator-home-workspace-activity-context";
import { Dialog, DialogContent, DialogTitle } from "@/components/ui/dialog";
import { FilterChip } from "@/components/ui/filter-chip";
import { FilterChipGroup } from "@/components/ui/filter-chip-group";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { DEV_CHROME_MARKER_CLASS, DEV_CHROME_SURFACE_CLASS } from "@/lib/dev-chrome-treatment";
import { cn } from "@/lib/utils";

import {
  DEV_QUICK_SWITCH_PANEL_TOGGLE_SHORTCUT,
  DEV_QUICK_SWITCH_PANEL_VISIBILITY_EVENT,
  setDevQuickSwitchPanelVisibility,
  useDevQuickSwitchPanelVisibility,
} from "@/lib/dev-quick-switch-panel-visibility";
import {
  isDevTestingOverridesEnabled,
  persistDevAgentExecutionModeOverride,
  persistDevRoleOverride,
  persistDevShellExperienceOverride,
  readDevAgentExecutionModeOverrideFromDocument,
  readDevRoleOverrideFromDocument,
  readDevShellExperienceOverrideFromDocument,
  reloadAfterDevTestingOverrideChange,
  resolveEffectiveDevAgentExecutionMode,
  type DevAgentExecutionModeOverride,
  type DevRoleOverride,
  type DevShellExperienceOverride,
} from "@/lib/dev-testing-overrides";
import {
  devTestingQuickSwitchDisclosureHrefFromSearch,
  parseDevTestingQuickSwitchOpenFromSearch,
} from "@/lib/dev-testing/dev-testing-quick-switch-disclosure-url";
import {
  isOperatorExperienceFullShellEnv,
  isBuyerPolishedOperatorShellEnv,
} from "@/lib/demo-ui-env";

type ShellOption = {
  value: DevShellExperienceOverride | "build-default";
  label: string;
};

type RoleOption = {
  value: DevRoleOverride | "build-default";
  label: string;
};

const SHELL_OPTIONS: ShellOption[] = [
  { value: "buyer-polished", label: "Buyer-polished" },
  { value: "full-operator", label: "Full operator" },
  { value: "build-default", label: "Build default" },
];

const ROLE_OPTIONS: RoleOption[] = [
  { value: "Employee", label: "Employee (full nav)" },
  { value: "Admin", label: "Admin" },
  { value: "Operator", label: "Operator" },
  { value: "Reader", label: "Reader" },
  { value: "Auditor", label: "Auditor" },
  { value: "build-default", label: "Build default" },
];

type AgentExecutionOption = {
  value: DevAgentExecutionModeOverride;
  label: string;
};

const AGENT_EXECUTION_OPTIONS: AgentExecutionOption[] = [
  { value: "Real", label: "Real API" },
  { value: "Simulator", label: "Simulator" },
];

function resolveBuildDefaultShellLabel(): string {
  const fullOperator = isOperatorExperienceFullShellEnv(null);

  return fullOperator ? "Full operator" : "Buyer-polished";
}

function selectShellOverride(value: DevShellExperienceOverride | "build-default"): void {
  if (value === "build-default") {
    persistDevShellExperienceOverride(null);
  } else {
    persistDevShellExperienceOverride(value);
  }

  reloadAfterDevTestingOverrideChange();
}

function selectRoleOverride(value: DevRoleOverride | "build-default"): void {
  if (value === "build-default") {
    persistDevRoleOverride(null);
  } else {
    persistDevRoleOverride(value);
  }

  reloadAfterDevTestingOverrideChange();
}

function selectAgentExecutionOverride(value: DevAgentExecutionModeOverride): void {
  if (value === "Real") {
    persistDevAgentExecutionModeOverride(null);
  } else {
    persistDevAgentExecutionModeOverride(value);
  }

  reloadAfterDevTestingOverrideChange();
}

type DevTestingQuickSwitchPanelProps = {
  /** Optional fallback when rendered outside the home workspace activity provider (tests). */
  readonly runIds?: readonly string[];
};

/** Local-dev keyboard drawer — shell density, role override, quick-jump links, and database reset. */
export function DevTestingQuickSwitchPanel(props: DevTestingQuickSwitchPanelProps): React.JSX.Element | null {
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const devTestingQuickSwitchOpenParam = searchParams.get("devTestingQuickSwitchOpen");
  const { recentRunIds: liveRecentRunIds } = useOperatorHomeWorkspaceActivity();
  const runIds = liveRecentRunIds.length > 0 ? liveRecentRunIds : (props.runIds ?? []);
  const { hidden: panelHidden } = useDevQuickSwitchPanelVisibility();
  const [mounted, setMounted] = useState(false);
  const [shellOverride, setShellOverride] = useState<DevShellExperienceOverride | null>(null);
  const [roleOverride, setRoleOverride] = useState<DevRoleOverride | null>(null);
  const [agentExecutionOverride, setAgentExecutionOverride] = useState<DevAgentExecutionModeOverride | null>(null);
  const {
    snapshot: quickJumpSnapshot,
    loading: quickJumpLoading,
    loadError: quickJumpLoadError,
    retry: retryQuickJumpSnapshot,
  } = useDevTestingQuickJumpSnapshot(runIds);

  const syncPanelOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(devTestingQuickSwitchDisclosureHrefFromSearch(searchParams.toString(), open, pathname), {
        scroll: false,
      });
    },
    [pathname, router, searchParams],
  );

  useEffect(() => {
    if (!isDevTestingOverridesEnabled()) {
      return;
    }

    if (parseDevTestingQuickSwitchOpenFromSearch(devTestingQuickSwitchOpenParam)) {
      setDevQuickSwitchPanelVisibility(false);
    }
  }, [devTestingQuickSwitchOpenParam]);

  useEffect(() => {
    if (!isDevTestingOverridesEnabled()) {
      return;
    }

    const onVisibilityChanged = (event: Event): void => {
      if (!(event instanceof CustomEvent) || typeof event.detail !== "object" || event.detail === null) {
        return;
      }

      const detail = event.detail as { hidden?: unknown };

      if (typeof detail.hidden !== "boolean") {
        return;
      }

      syncPanelOpenToUrl(!detail.hidden);
    };

    window.addEventListener(DEV_QUICK_SWITCH_PANEL_VISIBILITY_EVENT, onVisibilityChanged);

    return () => {
      window.removeEventListener(DEV_QUICK_SWITCH_PANEL_VISIBILITY_EVENT, onVisibilityChanged);
    };
  }, [syncPanelOpenToUrl]);

  useEffect(() => {
    setShellOverride(readDevShellExperienceOverrideFromDocument());
    setRoleOverride(readDevRoleOverrideFromDocument());
    setAgentExecutionOverride(readDevAgentExecutionModeOverrideFromDocument());
    setMounted(true);
  }, []);

  const effectiveShellLabel = useMemo(() => {
    if (shellOverride === "full-operator") {
      return "Full operator";
    }

    if (shellOverride === "buyer-polished") {
      return "Buyer-polished";
    }

    return resolveBuildDefaultShellLabel();
  }, [shellOverride]);

  const effectiveAgentExecutionMode = useMemo(
    () => resolveEffectiveDevAgentExecutionMode(agentExecutionOverride),
    [agentExecutionOverride],
  );

  if (!isDevTestingOverridesEnabled() || !mounted) {
    return null;
  }

  const buyerPolishedChrome = isBuyerPolishedOperatorShellEnv();

  return (
    <Dialog
      open={!panelHidden}
      onOpenChange={(open) => {
        setDevQuickSwitchPanelVisibility(!open);
        syncPanelOpenToUrl(open);
      }}
    >
      <DialogContent
        data-testid="dev-testing-quick-switch"
        className={cn(
          DEV_CHROME_SURFACE_CLASS,
          DEV_CHROME_MARKER_CLASS,
          "max-h-[min(90vh,48rem)] max-w-2xl overflow-y-auto",
        )}
        closeAriaLabel="Close dev testing quick switch"
      >
        <DialogTitle>Dev testing quick switch</DialogTitle>
        <div className="space-y-4" aria-label="Development testing quick switch">
          <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
            Overrides persist in this browser only. Active shell:{" "}
            <strong>{effectiveShellLabel}</strong>
            {roleOverride !== null ? (
              <>
                {" "}
                · role override <strong>{roleOverride}</strong>
              </>
            ) : null}
            {" "}
            · agent execution <strong>{effectiveAgentExecutionMode}</strong>
            {buyerPolishedChrome ? null : " · buyer-polished chrome off (demo build)"}. Press{" "}
            <kbd className="rounded border border-neutral-300 bg-white px-1 py-0.5 font-mono text-[11px] dark:border-neutral-600 dark:bg-neutral-800">
              {DEV_QUICK_SWITCH_PANEL_TOGGLE_SHORTCUT}
            </kbd>{" "}
            to close this drawer.
          </p>

          <div className="flex flex-col gap-2">
            <p className={cn("m-0 font-medium text-neutral-700 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
              Shell density
            </p>
            <FilterChipGroup className="flex flex-wrap gap-2" aria-label="Shell density override">
              {SHELL_OPTIONS.map((option) => {
                const selected =
                  option.value === "build-default"
                    ? shellOverride === null
                    : shellOverride === option.value;

                return (
                  <FilterChip
                    key={option.value}
                    aria-pressed={selected}
                    data-testid={`dev-shell-option-${option.value}`}
                    onClick={() => selectShellOverride(option.value)}
                  >
                    {option.label}
                  </FilterChip>
                );
              })}
            </FilterChipGroup>
          </div>

          <div className="flex flex-col gap-2">
            <p className={cn("m-0 font-medium text-neutral-700 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
              Agent execution (API host)
            </p>
            <FilterChipGroup className="flex flex-wrap gap-2" aria-label="Agent execution mode override">
              {AGENT_EXECUTION_OPTIONS.map((option) => {
                const selected = effectiveAgentExecutionMode === option.value;

                return (
                  <FilterChip
                    key={option.value}
                    aria-pressed={selected}
                    data-testid={`dev-agent-execution-option-${option.value.toLowerCase()}`}
                    onClick={() => selectAgentExecutionOverride(option.value)}
                  >
                    {option.label}
                  </FilterChip>
                );
              })}
            </FilterChipGroup>
          </div>

          <div className="flex flex-col gap-2">
            <p className={cn("m-0 font-medium text-neutral-700 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
              Dev role (nav + dev-bypass API)
            </p>
            <FilterChipGroup className="flex flex-wrap gap-2" aria-label="Dev role override">
              {ROLE_OPTIONS.map((option) => {
                const selected =
                  option.value === "build-default" ? roleOverride === null : roleOverride === option.value;

                return (
                  <FilterChip
                    key={option.value}
                    aria-pressed={selected}
                    data-testid={`dev-role-option-${option.value}`}
                    onClick={() => selectRoleOverride(option.value)}
                  >
                    {option.label}
                  </FilterChip>
                );
              })}
            </FilterChipGroup>
          </div>

          <DevTestingQuickJumpLinks
            snapshot={quickJumpSnapshot}
            loading={quickJumpLoading}
            loadError={quickJumpLoadError}
            onRetry={retryQuickJumpSnapshot}
          />

          <DevTestingResetDatabaseButton />
        </div>
      </DialogContent>
    </Dialog>
  );
}
