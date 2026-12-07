"use client";

import type { ComponentType } from "react";

import { createDeferredComponentFromManifest } from "@/lib/operator/load-deferred-chunk-from-manifest";

import type { AppShellMainAffordancesTeachingProps } from "@/components/shell/AppShellMainAffordancesTeaching";

/** Teaching coaches / FAB / hint strips — idle-gated from AppShellMainAffordances. */
export const AppShellMainAffordancesTeachingDeferred: ComponentType<AppShellMainAffordancesTeachingProps> =
  createDeferredComponentFromManifest("app-shell-main-affordances-teaching", {
    suppressLoading: true,
  }) as ComponentType<AppShellMainAffordancesTeachingProps>;
