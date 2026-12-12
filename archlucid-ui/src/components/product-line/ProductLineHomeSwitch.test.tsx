import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { ProductLineHomeSwitch } from "@/components/product-line/ProductLineHomeSwitch";
import { INTERNAL_PRODUCT_LINE_PATH } from "@/lib/product-line/product-line-catalog";
import {
  ARCHITECTURE_HOME_SECURITY_ENV_HINT_TITLE,
  PRODUCT_LINE_HOME_JOB_ARCHITECTURE_OPEN_LIST_LABEL,
  PRODUCT_LINE_HOME_JOB_ARCHITECTURE_TITLE,
  PRODUCT_LINE_HOME_JOB_SECURITY_OUTCOME,
  PRODUCT_LINE_HOME_JOB_SECURITY_TITLE,
  PRODUCT_LINE_OPEN_INTERNAL_LINK_LABEL,
} from "@/lib/product-line/product-line-copy";

const productLineMock = vi.hoisted(() => ({ value: "architecture" as "architecture" | "security" }));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({
    productLine: productLineMock.value,
    assignmentOverrides: {},
    setProductLine: () => {},
    setHrefAssignment: () => {},
    resetHrefAssignment: () => {},
    resetAllAssignments: () => {},
  }),
}));

vi.mock("@/app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient", () => ({
  InfrastructureOverviewClient: ({ secureNowHome }: { secureNowHome?: boolean }) => (
    <div data-testid="infrastructure-overview-home-stub" data-home-context={secureNowHome}>infrastructure overview</div>
  ),
}));

describe("ProductLineHomeSwitch", () => {
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it("renders the architecture home slot when the shell is Architecture", () => {
    productLineMock.value = "architecture";

    render(
      <ProductLineHomeSwitch architectureHome={<p data-testid="architecture-home-stub">architecture home</p>} />,
    );

    expect(screen.getByTestId("architecture-home-stub")).toBeInTheDocument();
    expect(screen.queryByTestId("infrastructure-overview-home-stub")).not.toBeInTheDocument();
    expect(screen.queryByTestId("product-line-switch-bar")).not.toBeInTheDocument();
    expect(screen.queryByTestId("product-line-home-job-chooser")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: PRODUCT_LINE_HOME_JOB_ARCHITECTURE_TITLE })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: PRODUCT_LINE_HOME_JOB_SECURITY_TITLE })).not.toBeInTheDocument();
    expect(screen.queryByText(PRODUCT_LINE_HOME_JOB_SECURITY_OUTCOME)).not.toBeInTheDocument();
    expect(
      screen.queryByRole("link", { name: PRODUCT_LINE_HOME_JOB_ARCHITECTURE_OPEN_LIST_LABEL }),
    ).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "See what this Azure estate can reach" })).not.toBeInTheDocument();
  });

  it("renders the infrastructure overview home when the shell is Security", async () => {
    productLineMock.value = "security";

    render(<ProductLineHomeSwitch />);

    expect(await screen.findByTestId("infrastructure-overview-home-stub")).toHaveAttribute("data-home-context", "true");
    expect(screen.queryByTestId("architecture-home-stub")).not.toBeInTheDocument();
    expect(screen.queryByTestId("product-line-switch-bar")).not.toBeInTheDocument();
    expect(screen.queryByTestId("product-line-home-job-chooser")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: PRODUCT_LINE_HOME_JOB_ARCHITECTURE_TITLE })).not.toBeInTheDocument();
  });

  it("does not offer an architecture review job when this process hosts the architecture home", async () => {
    productLineMock.value = "security";

    render(
      <ProductLineHomeSwitch architectureHome={<p data-testid="architecture-home-stub">architecture home</p>} />,
    );

    expect(await screen.findByTestId("infrastructure-overview-home-stub")).toHaveAttribute("data-home-context", "true");
    expect(screen.queryByTestId("architecture-home-stub")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: PRODUCT_LINE_HOME_JOB_ARCHITECTURE_TITLE })).not.toBeInTheDocument();
    expect(
      screen.queryByRole("link", { name: PRODUCT_LINE_HOME_JOB_ARCHITECTURE_OPEN_LIST_LABEL }),
    ).not.toBeInTheDocument();
  });

  it("hides the architecture job on the UHG edition", async () => {
    productLineMock.value = "security";
    vi.stubEnv("NEXT_PUBLIC_SECURENOW_EDITION", "uhg");

    render(
      <ProductLineHomeSwitch architectureHome={<p data-testid="architecture-home-stub">architecture home</p>} />,
    );

    expect(await screen.findByTestId("infrastructure-overview-home-stub")).toHaveAttribute("data-home-context", "true");
    expect(screen.queryByRole("button", { name: PRODUCT_LINE_HOME_JOB_ARCHITECTURE_TITLE })).not.toBeInTheDocument();
  });

  it("shows the dual-start hint with an Internal product-line link", () => {
    productLineMock.value = "architecture";

    render(<ProductLineHomeSwitch />);

    expect(screen.getByTestId("architecture-home-security-env-hint")).toBeInTheDocument();
    expect(screen.getByText(ARCHITECTURE_HOME_SECURITY_ENV_HINT_TITLE)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: PRODUCT_LINE_OPEN_INTERNAL_LINK_LABEL })).toHaveAttribute(
      "href",
      INTERNAL_PRODUCT_LINE_PATH,
    );
    expect(screen.queryByTestId("product-line-switch-bar")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: PRODUCT_LINE_HOME_JOB_ARCHITECTURE_TITLE })).not.toBeInTheDocument();
  });
});
