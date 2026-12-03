import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { FindingPolicyPackBadge } from "@/components/findings/FindingPolicyPackBadge";

describe("FindingPolicyPackBadge", () => {
  it("renders a linked pack badge by default", () => {
    render(
      <FindingPolicyPackBadge
        policyPackId="healthcare-claims-v3"
        policyPackLabel="Enterprise Privacy Policy Pack v3"
      />,
    );

    const link = screen.getByTestId("finding-policy-pack-badge");
    expect(link).toHaveAttribute("href", "/governance/policy-packs?packId=healthcare-claims-v3");
    expect(link.className).toMatch(/underline/);
    expect(screen.getByText("Pack Enterprise Privacy Policy Pack v3")).toBeInTheDocument();
  });

  it("renders a button when preview click handler is provided", () => {
    const onPreviewClick = vi.fn();

    render(
      <FindingPolicyPackBadge
        policyPackId="healthcare-claims-v3"
        policyPackLabel="Enterprise Privacy Policy Pack v3"
        onPreviewClick={onPreviewClick}
      />,
    );

    const preview = screen.getByRole("button", { name: /Pack Enterprise Privacy Policy Pack v3/i });
    expect(preview).toBeInTheDocument();
    fireEvent.click(preview);
    expect(onPreviewClick).toHaveBeenCalledTimes(1);
  });

  it("renders not-stored copy when pack id and label are missing", () => {
    render(<FindingPolicyPackBadge policyPackId="" policyPackLabel={null} />);

    expect(screen.getByText("Policy pack id was not stored.")).toBeInTheDocument();
  });
});
