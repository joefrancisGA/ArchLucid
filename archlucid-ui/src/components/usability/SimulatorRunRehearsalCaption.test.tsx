import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import {
  MIXED_MODE_AI_OPERATION_NOTICE_TITLE,
  SIMULATOR_MODE_AI_OPERATION_NOTICE_TITLE,
} from "@/lib/simulator-mode-chrome-copy";
import { StructuralExecutionModeWire } from "@/lib/structural-execution-mode";

import { SimulatorRunRehearsalCaption } from "./SimulatorRunRehearsalCaption";

vi.mock("@/hooks/use-agent-execution-mode", () => ({
  useAgentExecutionMode: () => ({
    mode: "Real",
    isSimulator: false,
  }),
}));

describe("SimulatorRunRehearsalCaption", () => {
  it("shows mixed execution honesty when structural mode is Mixed", () => {
    render(<SimulatorRunRehearsalCaption structuralExecutionMode={StructuralExecutionModeWire.Mixed} />);

    expect(screen.getByText(MIXED_MODE_AI_OPERATION_NOTICE_TITLE)).toBeInTheDocument();
    expect(screen.queryByText(SIMULATOR_MODE_AI_OPERATION_NOTICE_TITLE)).not.toBeInTheDocument();
  });

  it("shows simulator rehearsal copy for Simulator runs", () => {
    render(<SimulatorRunRehearsalCaption structuralExecutionMode={StructuralExecutionModeWire.Simulator} />);

    expect(screen.getByText(SIMULATOR_MODE_AI_OPERATION_NOTICE_TITLE)).toBeInTheDocument();
  });
});