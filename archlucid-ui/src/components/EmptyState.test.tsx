import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { Bell } from "lucide-react";

import { EmptyState } from "./EmptyState";

describe("EmptyState — renders core content", () => {
  it("shows title, description, and icon", () => {
    render(
      <EmptyState
        icon={Bell}
        title="Test title"
        description="Test description body."
        actions={[{ label: "Go", href: "/runs" }]}
      />,
    );

    expect(screen.getByRole("heading", { name: "Test title" })).toBeInTheDocument();
    expect(screen.getByText("Test description body.")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Go" })).toHaveAttribute("href", "/runs");
  });
});

describe("EmptyState — help link", () => {
  it("renders learn more when helpTopicPath is set", () => {
    render(
      <EmptyState title="T" description="D" actions={[]} helpTopicPath="alerts" />,
    );

    expect(screen.getByRole("link", { name: "Learn more" })).toHaveAttribute("href", "/help/alerts");
  });

  it("omits learn more when helpTopicPath is absent", () => {
    render(<EmptyState title="T" description="D" actions={[]} />);

    expect(screen.queryByRole("link", { name: "Learn more" })).toBeNull();
  });
});

describe("EmptyState — actions", () => {
  it("uses outline for second action", () => {
    render(
      <EmptyState
        title="T"
        description="D"
        actions={[
          { label: "Primary", href: "/a" },
          { label: "Secondary", href: "/b", variant: "outline" },
        ]}
      />,
    );

    const primary = screen.getByRole("link", { name: "Primary" });
    const secondary = screen.getByRole("link", { name: "Secondary" });

    expect(primary.className).toMatch(/al-primary-action-bg/);
    expect(secondary.className).toMatch(/border/);
  });
});

describe("EmptyState — status role", () => {
  it("exposes status landmark with aria-label", () => {
    render(<EmptyState title="Empty here" description="Nothing to see." actions={[]} />);

    expect(screen.getByRole("status", { name: "Empty here" })).toBeInTheDocument();
  });
});

describe("EmptyState — getting started steps", () => {
  it("renders ordered guidance when gettingStarted is provided", () => {
    render(
      <EmptyState
        title="T"
        description="D"
        actions={[]}
        gettingStarted={{
          heading: "First actions",
          steps: ["Step one", "Step two"],
        }}
      />,
    );

    expect(screen.getByText("First actions")).toBeInTheDocument();
    expect(screen.getByText("Step one")).toBeInTheDocument();
    expect(screen.getByText("Step two")).toBeInTheDocument();
    expect(screen.getByRole("list")).toBeInTheDocument();
  });
});

describe("EmptyState — filtered results", () => {
  it("offers filter recovery only when filters hide every row", () => {
    const recoveryHint = /No rows match your current filters.*clear filters or broaden the search/i;
    const { rerender } = render(<EmptyState title="No results" description="Nothing to show." />);

    expect(screen.queryByText(recoveryHint)).not.toBeInTheDocument();

    rerender(<EmptyState title="No results" description="Nothing to show." filteredEmpty />);

    expect(screen.getByText(recoveryHint)).toBeInTheDocument();
  });
});
