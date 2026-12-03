import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { AwsTrustPolicyStarterPanel } from "./AwsTrustPolicyStarterPanel";
import { GcpWifStarterPanel } from "./GcpWifStarterPanel";

describe("cloud setup template clipboard recovery", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it.each([
    { Panel: AwsTrustPolicyStarterPanel, buttonName: "Copy IAM trust policy template", templateTestId: "aws-trust-starter-trust-policy-template" },
    { Panel: GcpWifStarterPanel, buttonName: "Copy gcloud pool-provider starter script", templateTestId: "gcp-wif-starter-script-template" },
  ])("offers manual copy when clipboard permission is denied for $buttonName", async ({ Panel, buttonName, templateTestId }) => {
    const writeText = vi.fn(async () => {
      throw new DOMException("Permission denied", "NotAllowedError");
    });
    vi.stubGlobal("navigator", Object.assign(Object.create(navigator), { clipboard: { writeText } }));

    render(<Panel />);
    fireEvent.click(screen.getByRole("button", { name: buttonName }));

    expect(await screen.findByRole("alert")).toHaveTextContent(/copy it manually/i);
    expect(writeText).toHaveBeenCalledWith(expect.any(String));
    expect(screen.getByTestId(templateTestId)).toBeVisible();
  });
});
