import { render } from "@testing-library/react";
import { axe, toHaveNoViolations } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { DownloadManifestButton } from "@/components/DownloadManifestButton";

expect.extend(toHaveNoViolations);

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => true,
}));

describe("score lift round201 blocked export axe", () => {
  it("blocked manifest JSON download prerequisite has no serious axe violations", async () => {
    const { container, getByTestId } = render(
      <DownloadManifestButton runId="run-unsealed" manifestVersion={null} buyerPolishedLayout />,
    );
    expect(getByTestId("download-manifest-json-unsealed-not-load-failure")).toBeTruthy();
    expect(await axe(container)).toHaveNoViolations();
  });
});