import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import {
  SLACK_INTEGRATION_EMPTY_DESCRIPTION,
  SLACK_INTEGRATION_EMPTY_TITLE,
} from "@/lib/slack-integration-page-copy";

import { SlackDestinationsPanel } from "./SlackDestinationsPanel";

const baseProps = {
  destinations: [],
  canMutate: true,
  testingId: null,
  rowTestFeedback: {},
  onRefresh: vi.fn(),
  onTest: vi.fn(),
  onToggle: vi.fn(),
} as const;

describe("SlackDestinationsPanel (ASPECTS-FE-D-43941)", () => {
  it("shows loading chrome instead of empty state while loading with zero rows", () => {
    render(<SlackDestinationsPanel {...baseProps} loading />);

    expect(screen.getByTestId("slack-destinations-loading")).toHaveTextContent(/Loading destinations/i);
    expect(screen.queryByTestId("slack-destinations-empty-state")).not.toBeInTheDocument();
  });

  it("shows empty state only after a successful load with zero rows", () => {
    render(<SlackDestinationsPanel {...baseProps} loading={false} />);

    expect(screen.getByTestId("slack-destinations-empty-state")).toHaveTextContent(SLACK_INTEGRATION_EMPTY_TITLE);
    expect(screen.getByTestId("slack-destinations-empty-state")).toHaveTextContent(SLACK_INTEGRATION_EMPTY_DESCRIPTION);
    expect(screen.queryByTestId("slack-destinations-loading")).not.toBeInTheDocument();
  });
});