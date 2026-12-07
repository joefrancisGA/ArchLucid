"use client";

import { useEffect, useState } from "react";

import { useOperatorNavAuthority } from "@/components/operator/OperatorNavAuthorityProvider";
import { isShowSystemAdministrationNavEnabled } from "@/lib/features";
import { AUTHORITY_RANK } from "@/lib/nav-authority";
import {
  ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT,
  readOperatorScopeFromStorage,
} from "@/lib/operator/operator-scope-storage";
import { useSupportBundleDownload } from "@/lib/use-support-bundle-download";

import type { AdminSupportPageServerLoad } from "./load-admin-support-page-data";

function readWorkspaceLabelFromOperatorScope(): string | null {
  const scope = readOperatorScopeFromStorage();

  if (scope === null) {
    return null;
  }

  if (scope.workspaceLabel.trim().length > 0) {
    return scope.workspaceLabel.trim();
  }

  return scope.workspaceId;
}

export type UseAdminSupportPageModel = {
  readonly downloading: boolean;
  readonly bundleStatus: ReturnType<typeof useSupportBundleDownload>["bundleStatus"];
  readonly error: string | null;
  readonly lastGeneratedAt: Date | null;
  readonly isDemo: boolean;
  readonly canGenerateBundle: boolean;
  readonly showInternalDiagnostics: boolean;
  readonly workspaceLabel: string | null;
  readonly onDownload: () => Promise<void>;
};

export function useAdminSupportPage(loaded: AdminSupportPageServerLoad): UseAdminSupportPageModel {
  const isDemo = loaded.demo;
  const { callerAuthorityRank } = useOperatorNavAuthority();
  const { downloading, bundleStatus, error, lastGeneratedAt, onDownload } = useSupportBundleDownload();

  const canGenerateBundle = callerAuthorityRank >= AUTHORITY_RANK.ExecuteAuthority;
  const showInternalDiagnostics = isShowSystemAdministrationNavEnabled();

  const [workspaceLabel, setWorkspaceLabel] = useState<string | null>(() => readWorkspaceLabelFromOperatorScope());

  useEffect(() => {
    const syncWorkspaceLabel = () => {
      setWorkspaceLabel(readWorkspaceLabelFromOperatorScope());
    };

    syncWorkspaceLabel();
    window.addEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, syncWorkspaceLabel);

    return () => {
      window.removeEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, syncWorkspaceLabel);
    };
  }, []);

  return {
    downloading,
    bundleStatus,
    error,
    lastGeneratedAt,
    isDemo,
    canGenerateBundle,
    showInternalDiagnostics,
    workspaceLabel,
    onDownload,
  };
}
