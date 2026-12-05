import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const { fetchView } = vi.hoisted(() => ({ fetchView: vi.fn() }));
vi.mock("@/lib/digest/exec-digest-sponsor-deep-link-server", () => ({
  fetchExecDigestSponsorDeepLinkView: fetchView,
}));
vi.mock("./_sections/ExecDigestSponsorDeepLinkIssuePage", () => ({
  ExecDigestSponsorMissingTokenPage: () => <p>Missing digest token</p>,
  ExecDigestSponsorUnavailablePage: () => <p>Unavailable digest</p>,
  ExecDigestSponsorRunCollateralMissingTokenPage: () => <p>Missing collateral token</p>,
  ExecDigestSponsorRunCollateralUnavailablePage: () => <p>Unavailable collateral</p>,
}));
vi.mock("./_sections/ExecDigestSponsorDeepLinkPanel", () => ({
  ExecDigestSponsorDeepLinkPanel: () => <p>Sponsor view</p>,
}));

import DigestPage from "./page";
import CollateralPage from "./run/[runId]/page";

const runId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

describe("sponsor page token query state", () => {
  beforeEach(() => fetchView.mockReset());

  it("treats multiple supplied values as an unusable digest link", async () => {
    const searchParams = Promise.resolve({ token: ["sample-one", "sample-two"] });
    render(await DigestPage({ searchParams }));
    expect(screen.getByText("Missing digest token")).toBeInTheDocument();
    expect(fetchView).not.toHaveBeenCalled();
  });

  it("treats multiple supplied values as an unusable collateral link", async () => {
    const searchParams = Promise.resolve({ token: ["sample-one", "sample-two"] });
    render(await CollateralPage({ params: Promise.resolve({ runId }), searchParams }));
    expect(screen.getByText("Missing collateral token")).toBeInTheDocument();
    expect(fetchView).not.toHaveBeenCalled();
  });

  it("still forwards a single trimmed value for verification", async () => {
    fetchView.mockResolvedValue({ target: "digest" });
    render(await DigestPage({ searchParams: Promise.resolve({ token: " sample " }) }));
    expect(screen.getByText("Sponsor view")).toBeInTheDocument();
    expect(fetchView).toHaveBeenCalledExactlyOnceWith("sample");
  });
});
