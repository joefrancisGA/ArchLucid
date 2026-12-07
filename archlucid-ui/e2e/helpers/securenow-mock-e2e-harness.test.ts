import { describe, expect, it } from "vitest";

import {
  SECURENOW_MOCK_E2E_STANDALONE_DIST_DIR,
  isSecureNowCoupledArchLucidMockE2e,
  secureNowMockE2eWebServerEnv,
  secureNowRemediationFactoryPathInspectHref,
} from "./securenow-mock-e2e-harness";
import { resolveNextDistDirName } from "./next-dist-dir";

describe("securenow-mock-e2e-harness", () => {
  it("defaults SecureNow mock webServer to standalone security dist", () => {
    expect(secureNowMockE2eWebServerEnv({})).toEqual({
      NEXT_PUBLIC_ARCHLUCID_PRODUCT: "security",
      NEXT_DIST_DIR: SECURENOW_MOCK_E2E_STANDALONE_DIST_DIR,
    });
  });

  it("honors explicit NEXT_DIST_DIR overrides for prebuilt skip-build runs", () => {
    expect(
      secureNowMockE2eWebServerEnv({
        NEXT_DIST_DIR: ".next-security-uhg",
      }).NEXT_DIST_DIR,
    ).toBe(".next-security-uhg");
    expect(resolveNextDistDirName({ NEXT_DIST_DIR: ".next-security-uhg" })).toBe(".next-security-uhg");
  });

  it("treats coupled mode as opt-in via MOCK_E2E_SECURENOW_COUPLED", () => {
    expect(isSecureNowCoupledArchLucidMockE2e({})).toBe(false);
    expect(isSecureNowCoupledArchLucidMockE2e({ MOCK_E2E_SECURENOW_COUPLED: "1" })).toBe(true);
  });

  it("builds remediation-factory Path inspect href on the SecureNow operator route", () => {
    expect(secureNowRemediationFactoryPathInspectHref("fixture-path-01")).toBe(
      "/security/remediation-factory?pathId=fixture-path-01",
    );
  });
});