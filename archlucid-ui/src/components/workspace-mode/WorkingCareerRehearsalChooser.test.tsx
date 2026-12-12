import { fireEvent, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { WorkingCareerRehearsalChooser } from "@/components/workspace-mode/WorkingCareerRehearsalChooser";
import { TooltipProvider } from "@/components/ui/tooltip";
import {
  WORKING_CAREER_DOOR_HOST_SIMULATOR_BLOCKED_DETAIL,
} from "@/lib/governance/working-career-door-gate-copy";
import {
  WORKING_CAREER_DOOR_LABEL,
  WORKING_CAREER_REHEARSAL_DOOR_CHANGE_CANCEL_ACTION,
  WORKING_CAREER_REHEARSAL_DOOR_CHANGE_CONFIRM_ACTION,
  WORKING_CAREER_REHEARSAL_DOOR_CHANGE_CONFIRM_TITLE,
  WORKING_REHEARSAL_DOOR_LABEL,
} from "@/lib/governance/working-career-rehearsal-door-copy";
import { renderWithOperatorQuery } from "@/testing/render-with-operator-query";

const workspaceModeMock = vi.hoisted(() => ({
  mode: "working" as "guided" | "working",
  mounted: true,
}));

const doorMock = vi.hoisted(() => ({
  door: "rehearsal" as "career" | "rehearsal",
  mounted: true,
  setDoor: vi.fn(),
}));

const gateMock = vi.hoisted(() => ({
  isCareerExecuteBlocked: false,
  blockReason: null as string | null,
  blockedDetail: null as string | null,
  platformSettingsHref: "/administration/model-governance",
}));

const evaluateGateMock = vi.hoisted(() =>
  vi.fn((door: "career" | "rehearsal") => ({
    isCareerExecuteBlocked: door === "career" && gateMock.isCareerExecuteBlocked,
    blockReason: door === "career" ? gateMock.blockReason : null,
    blockedDetail: door === "career" ? gateMock.blockedDetail : null,
    platformSettingsHref: "/administration/model-governance",
  })),
);

const inFlightReviewMock = vi.hoisted(() => ({ value: false }));
const sampleWorkspaceMock = vi.hoisted(() => ({ isSample: false, hasRuns: true }));
const localDevRecordStartupMock = vi.hoisted(() => ({ enabled: false }));

const sessionModeMock = vi.hoisted(() => ({
  mode: "Simulator" as "Real" | "Simulator",
}));

const readinessMock = vi.hoisted(() => ({
  hostMode: "Simulator" as "Real" | "Simulator" | null,
  isSessionReal: false,
  isReady: false,
  isLoading: false,
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({
    mode: workspaceModeMock.mode,
    mounted: workspaceModeMock.mounted,
    accountSyncState: "synced",
    isWorkingMode: workspaceModeMock.mode === "working",
    setAndPersist: vi.fn(),
  }),
}));

vi.mock("@/hooks/use-working-career-rehearsal-door", () => ({
  useWorkingCareerRehearsalDoor: () => ({
    door: doorMock.door,
    mounted: doorMock.mounted,
    setDoor: doorMock.setDoor,
  }),
}));

vi.mock("@/hooks/use-working-career-door-gate", () => ({
  useWorkingCareerDoorGate: () => ({
    isCareerExecuteBlocked: gateMock.isCareerExecuteBlocked,
    blockReason: gateMock.blockReason,
    blockedDetail: gateMock.blockedDetail,
    platformSettingsHref: gateMock.platformSettingsHref,
  }),
  useEvaluateWorkingCareerDoorGate: () => evaluateGateMock,
}));

vi.mock("@/hooks/use-has-in-flight-review-pipeline", () => ({
  useHasInFlightReviewPipeline: () => inFlightReviewMock.value,
}));

vi.mock("@/hooks/use-agent-execution-mode", () => ({
  useAgentExecutionMode: () => ({
    mode: sessionModeMock.mode,
    isLoading: false,
  }),
}));

vi.mock("@/hooks/session-ai-readiness-context", () => ({
  useSessionAiReadiness: () => readinessMock,
}));

vi.mock("@/hooks/use-effective-operator-scope", () => ({
  useIsSampleWorkspaceSession: () => sampleWorkspaceMock.isSample,
}));

vi.mock("@/lib/operator/operator-run-presence", () => ({
  readHasExistingRunsCache: () => sampleWorkspaceMock.hasRuns,
}));

vi.mock("@/lib/operator/operator-scope-actions", () => ({
  visitSampleWorkspaceScope: vi.fn(),
}));

vi.mock("@/lib/governance/local-dev-record-startup", () => ({
  shouldBypassSampleWorkspaceRecordPin: () => localDevRecordStartupMock.enabled,
}));

describe("WorkingCareerRehearsalChooser", () => {
  beforeEach(() => {
    workspaceModeMock.mode = "working";
    workspaceModeMock.mounted = true;
    doorMock.door = "rehearsal";
    doorMock.mounted = true;
    gateMock.isCareerExecuteBlocked = false;
    gateMock.blockReason = null;
    gateMock.blockedDetail = null;
    sessionModeMock.mode = "Simulator";
    readinessMock.hostMode = "Simulator";
    readinessMock.isSessionReal = false;
    doorMock.setDoor.mockReset();
    evaluateGateMock.mockClear();
    inFlightReviewMock.value = false;
    sampleWorkspaceMock.isSample = false;
    sampleWorkspaceMock.hasRuns = true;
    localDevRecordStartupMock.enabled = false;
  });

  it("renders Career and Rehearsal segmented controls in Working mode", () => {
    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    expect(screen.getByTestId("working-career-rehearsal-chooser")).toBeInTheDocument();
    expect(screen.getByText("Review type")).toBeInTheDocument();
    expect(screen.getByTestId("working-career-rehearsal-chooser")).toHaveAttribute(
      "data-chooser-source",
      "command-bar",
    );
    expect(screen.getByTestId("working-career-rehearsal-door-career")).toHaveTextContent(
      WORKING_CAREER_DOOR_LABEL,
    );
    expect(screen.getByTestId("working-career-rehearsal-door-rehearsal")).toHaveTextContent(
      WORKING_REHEARSAL_DOOR_LABEL,
    );
    expect(screen.getByTestId("working-career-rehearsal-door-rehearsal")).toHaveAttribute(
      "aria-pressed",
      "true",
    );
    expect(screen.queryByTestId("working-career-rehearsal-active-door-tag")).not.toBeInTheDocument();
    expect(screen.queryByTestId("working-career-door-host-mode-rehearsal-simulator")).not.toBeInTheDocument();
  });

  it("hides in Guided mode", () => {
    workspaceModeMock.mode = "guided";

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    expect(screen.queryByTestId("working-career-rehearsal-chooser")).not.toBeInTheDocument();
  });

  it("does not duplicate a Record chip when Career is selected", () => {
    doorMock.door = "career";

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    expect(screen.queryByTestId("working-career-rehearsal-active-door-tag")).not.toBeInTheDocument();
    expect(screen.getByText("Review type")).toBeInTheDocument();
    expect(screen.getByTestId("working-career-rehearsal-door-career")).toHaveAttribute(
      "aria-pressed",
      "true",
    );
  });

  it("calls setDoor when Career is available", () => {
    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    fireEvent.click(screen.getByTestId("working-career-rehearsal-door-career"));

    expect(doorMock.setDoor).toHaveBeenCalledWith("career");
  });

  it("shows blocked dialog instead of selecting Career when host cannot run Real", () => {
    gateMock.isCareerExecuteBlocked = true;
    gateMock.blockReason = "host-simulator-pinned";
    gateMock.blockedDetail = WORKING_CAREER_DOOR_HOST_SIMULATOR_BLOCKED_DETAIL;

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    fireEvent.click(screen.getByTestId("working-career-rehearsal-door-career"));

    expect(doorMock.setDoor).not.toHaveBeenCalled();
    expect(screen.getByTestId("working-career-door-blocked-dialog")).toBeInTheDocument();
    expect(screen.getByText(WORKING_CAREER_DOOR_HOST_SIMULATOR_BLOCKED_DETAIL)).toBeInTheDocument();
  });

  it("shows blocked tag and effective Rehearsal execute when Career is stored but blocked", () => {
    doorMock.door = "career";
    gateMock.isCareerExecuteBlocked = true;
    gateMock.blockReason = "host-simulator-pinned";
    gateMock.blockedDetail = WORKING_CAREER_DOOR_HOST_SIMULATOR_BLOCKED_DETAIL;

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    expect(screen.getByTestId("working-career-door-host-mode-career-simulator-blocked")).toBeInTheDocument();
    expect(screen.getByTestId("working-career-rehearsal-chooser")).toHaveAttribute(
      "data-effective-door",
      "rehearsal",
    );
    expect(screen.getByTestId("working-career-rehearsal-chooser")).toHaveAttribute(
      "data-door-host-mode-cell",
      "career-simulator-blocked",
    );
  });

  it("labels Rehearsal + Real as practice without duplicating the Practice chip", () => {
    doorMock.door = "rehearsal";
    sessionModeMock.mode = "Real";
    readinessMock.hostMode = "Real";
    readinessMock.isSessionReal = true;

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    expect(screen.queryByTestId("working-career-door-host-mode-rehearsal-real-practice")).not.toBeInTheDocument();
    expect(screen.getByTestId("working-career-rehearsal-chooser")).toHaveAttribute(
      "data-door-host-mode-cell",
      "rehearsal-real-practice",
    );
  });

  it("moves to Career with ArrowRight from Rehearsal on the segmented control", () => {
    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    fireEvent.keyDown(screen.getByTestId("working-career-rehearsal-door-rehearsal"), {
      key: "ArrowRight",
    });

    expect(doorMock.setDoor).toHaveBeenCalledWith("career");
  });

  it("marks the findings mount so it is the same control without a second shortcut host", () => {
    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser source="findings" />
      </TooltipProvider>,
    );

    expect(screen.getByTestId("working-career-rehearsal-chooser")).toHaveAttribute(
      "data-chooser-source",
      "findings",
    );
  });

  it("requires confirm before changing the door while a review is in flight", () => {
    inFlightReviewMock.value = true;

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    fireEvent.click(screen.getByTestId("working-career-rehearsal-door-career"));

    expect(doorMock.setDoor).not.toHaveBeenCalled();
    expect(screen.getByText(WORKING_CAREER_REHEARSAL_DOOR_CHANGE_CONFIRM_TITLE)).toBeInTheDocument();
    expect(screen.getByTestId("working-career-rehearsal-door-change-confirm")).toHaveTextContent(/artifacts/i);
    expect(screen.getByTestId("working-career-rehearsal-door-change-confirm")).toHaveTextContent(
      /does not stop the in-flight operation/i,
    );
  });

  it("applies the new door after in-flight confirm and does not cancel the run", () => {
    inFlightReviewMock.value = true;

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    fireEvent.click(screen.getByTestId("working-career-rehearsal-door-career"));
    fireEvent.click(screen.getByRole("button", { name: WORKING_CAREER_REHEARSAL_DOOR_CHANGE_CONFIRM_ACTION }));

    expect(doorMock.setDoor).toHaveBeenCalledWith("career");
    expect(doorMock.setDoor).toHaveBeenCalledTimes(1);
  });

  it("keeps the current door when in-flight confirm is dismissed", () => {
    inFlightReviewMock.value = true;

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    fireEvent.click(screen.getByTestId("working-career-rehearsal-door-career"));
    fireEvent.click(screen.getByRole("button", { name: WORKING_CAREER_REHEARSAL_DOOR_CHANGE_CANCEL_ACTION }));

    expect(doorMock.setDoor).not.toHaveBeenCalled();
  });

  it("allows Record on the sample workspace when local dev startup bypass is enabled", () => {
    sampleWorkspaceMock.isSample = true;
    localDevRecordStartupMock.enabled = true;
    doorMock.door = "rehearsal";

    renderWithOperatorQuery(
      <TooltipProvider>
        <WorkingCareerRehearsalChooser />
      </TooltipProvider>,
    );

    expect(screen.getByTestId("working-career-rehearsal-door-career")).not.toBeDisabled();

    fireEvent.click(screen.getByTestId("working-career-rehearsal-door-career"));

    expect(doorMock.setDoor).toHaveBeenCalledWith("career");
  });
});
