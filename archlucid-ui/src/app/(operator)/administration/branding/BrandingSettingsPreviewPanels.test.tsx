// @vitest-environment jsdom
import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { BrandingSettingsPreviewPanels } from "@/app/(operator)/administration/branding/BrandingSettingsPreviewPanels";
import type { TenantBrandingAdminSettingsState } from "@/app/(operator)/administration/branding/use-tenant-branding-admin-settings";
import {
  BRAND_CSS_VAR_NAMES,
  clearTenantBrandCssVars,
  PRODUCT_BRAND_CSS_DEFAULTS,
} from "@/lib/design-tokens-brand";

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "architecture" as const }),
}));

vi.mock("next/image", () => ({
  default: (props: { alt?: string }) => <img alt={props.alt ?? ""} />,
}));

function buildSettings(primaryColor: string): TenantBrandingAdminSettingsState {
  return {
    demoMode: false,
    loading: false,
    loadFailure: null,
    fields: {
      companyDisplayName: "Acme",
      companyLegalName: "",
      shortDisplayName: "",
      tagline: "",
      websiteUrl: "",
      supportUrl: "",
      primaryColor,
      secondaryColor: PRODUCT_BRAND_CSS_DEFAULTS.secondary,
      accentColor: PRODUCT_BRAND_CSS_DEFAULTS.accent,
      backgroundColor: PRODUCT_BRAND_CSS_DEFAULTS.background,
      foregroundColor: PRODUCT_BRAND_CSS_DEFAULTS.foreground,
      coBrandingEnabled: false,
      logoPrimaryAssetId: null,
      logoDarkAssetId: null,
      logoLightAssetId: null,
    },
    setFields: vi.fn(),
    serverIssues: [],
    fieldValidation: {
      valid: true,
      companyDisplayNameError: null,
      primaryColorError: null,
      backgroundColorError: null,
      foregroundColorError: null,
      activateReadinessMessage: null,
      blockingIssueCodes: [],
    },
    canActivateFromServer: false,
    canActivate: true,
    saveConfirmation: null,
    saveError: null,
    actionError: null,
    uploadingLogo: false,
    mutating: false,
    onSaveDraft: vi.fn(),
    onActivate: vi.fn(),
    onRevert: vi.fn(),
    onUploadPrimaryLogo: vi.fn(),
    activeSummary: { isActive: false },
  };
}

describe("BrandingSettingsPreviewPanels", () => {
  afterEach(() => {
    clearTenantBrandCssVars();
  });

  it("scopes draft brand css vars to the preview root and clears them on unmount", () => {
    clearTenantBrandCssVars();

    const { unmount } = render(
      <BrandingSettingsPreviewPanels settings={buildSettings("#112233")} />,
    );

    const previewRoot = screen.getByTestId("branding-preview-root");

    expect(previewRoot.style.getPropertyValue(BRAND_CSS_VAR_NAMES.primary)).toBe("#112233");
    expect(document.documentElement.style.getPropertyValue(BRAND_CSS_VAR_NAMES.primary)).toBe("");

    unmount();

    expect(previewRoot.style.getPropertyValue(BRAND_CSS_VAR_NAMES.primary)).toBe("");
    expect(document.documentElement.style.getPropertyValue(BRAND_CSS_VAR_NAMES.primary)).toBe("");
  });
});