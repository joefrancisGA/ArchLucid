/** Visible architecture draft save controls (CommandPaletteWorkActionBridge). */
export function queryVisibleArchitectureDraftSaveControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  const saveNow = document.querySelector<HTMLButtonElement>('[data-testid="architecture-save-draft-retry"]:not([disabled])');

  if (saveNow !== null) {
    return saveNow;
  }

  return document.querySelector<HTMLButtonElement>('[data-testid="architecture-save-and-exit"]:not([disabled])');
}

/** Visible tenant cost settings save control on workspace settings. */
export function queryVisibleTenantCostSettingsSaveControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  return document.querySelector<HTMLButtonElement>('[data-testid="tenant-cost-settings-save"]:not([disabled])');
}

export function isCommandPaletteTenantCostSettingsSaveAvailable(): boolean {
  return queryVisibleTenantCostSettingsSaveControl() !== null;
}

/** Visible review-detail save controls for guarded livelihood fields (LD-09). */
export function queryVisibleReviewDetailSaveControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  const dispositionSave = document.querySelector<HTMLButtonElement>(
    '[data-testid="finding-disposition-save"]:not([disabled])',
  );

  if (dispositionSave !== null) {
    return dispositionSave;
  }

  return document.querySelector<HTMLButtonElement>(
    '[data-testid="finding-remediation-save"]:not([disabled])',
  );
}

/** Finalize review CTA when the scorecard allows commit (LD-09 / TB-2005). */
export function queryVisibleFinalizeReviewControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  return document.querySelector<HTMLButtonElement>('[data-testid="commit-run-finalize"]:not([disabled])');
}

export function isCommandPaletteReviewSaveAvailable(): boolean {
  return queryVisibleReviewDetailSaveControl() !== null;
}

export function isCommandPaletteFinalizeReviewAvailable(): boolean {
  return queryVisibleFinalizeReviewControl() !== null;
}

/** Room elicitation command-bar control when review pipeline is complete (DR-16). */
export function queryVisibleReviewRoomEnterControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  return document.querySelector<HTMLButtonElement>('[data-testid="review-room-enter"]:not([disabled])');
}

export function isCommandPaletteRoomElicitationAvailable(): boolean {
  return queryVisibleReviewRoomEnterControl() !== null;
}

/** Extract & upload focus control when the drop zone is visible. */
export function queryVisibleExtractUploadFocusControl(): HTMLElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  return document.querySelector<HTMLElement>('[data-testid="extract-upload-drop-zone-surface"]');
}

export function queryVisibleExtractUploadCopyQuickStartControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  return document.querySelector<HTMLButtonElement>(
    '[data-testid="extract-upload-quick-start-copy"]:not([disabled])',
  );
}

export function isCommandPaletteExtractUploadFocusAvailable(): boolean {
  return queryVisibleExtractUploadFocusControl() !== null;
}

export function isCommandPaletteExtractUploadCopyQuickStartAvailable(): boolean {
  return queryVisibleExtractUploadCopyQuickStartControl() !== null;
}

/** SN-008 spawn-locked clone CTA on architecture desk or handoff surfaces. */
export function queryVisibleSpawnLockCloneSnapshotControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  return document.querySelector<HTMLButtonElement>(
    '[data-testid="architecture-spawn-lock-clone-snapshot"]:not([disabled])',
  );
}

export function isCommandPaletteCloneFromSnapshotAvailable(): boolean {
  return queryVisibleSpawnLockCloneSnapshotControl() !== null;
}

const REVERSIBLE_UNDO_CONTROL_SELECTOR = '[data-testid$="-undo"]:not([disabled])';

/** Most recent reversible-mutation Undo control (last in document order — LI-07). */
export function queryVisibleReversibleUndoControl(): HTMLButtonElement | null {
  if (typeof document === "undefined") {
    return null;
  }

  const undoButtons = document.querySelectorAll<HTMLButtonElement>(REVERSIBLE_UNDO_CONTROL_SELECTOR);

  if (undoButtons.length === 0) {
    return null;
  }

  return undoButtons[undoButtons.length - 1] ?? null;
}

export function isCommandPaletteReversibleUndoControlAvailable(): boolean {
  return queryVisibleReversibleUndoControl() !== null;
}
