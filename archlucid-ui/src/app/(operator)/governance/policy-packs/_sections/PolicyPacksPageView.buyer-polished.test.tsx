import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: (): boolean => true,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
}));

vi.mock("@/components/LayerHeader", () => ({
  LayerHeader: () => null,
}));

import { PolicyPacksPageView } from "./PolicyPacksPageView";
import type { PolicyPacksPageViewModel } from "./policy-packs-page-view-model";
import { policyPackBuyerLabel } from "@/lib/policy/policy-pack-buyer-label";
import {
  BUYER_POLICY_PACKS_PAGE_SUBTITLE,
  POLICY_PACKS_PAGE_SUBTITLE,
} from "@/lib/policy/policy-packs-page";
import {
  POLICY_PACKS_HUB_CLAIM_DISCIPLINE,
  POLICY_PACKS_HUB_FOLLOW_UPS_TITLE,
} from "@/lib/policy/policy-packs-hub-evidence-copy";
import {
  GOVERNANCE_POLICY_PACKS_BUYER_START_HERE_HELPER,
  GOVERNANCE_POLICY_PACKS_PAGE_LEAD,
  GOVERNANCE_POLICY_PACKS_PRIMARY_CONTENT_ID,
  GOVERNANCE_POLICY_PACKS_SKIP_LINK_LABEL,
} from "@/lib/governance-policy-packs-page-copy";
import type { EffectivePolicyPackSet, PolicyPack, PolicyPackContentDocument } from "@/types/policy-packs";

const selectedPack: PolicyPack = {
  policyPackId: "demo-enterprise-privacy-pack",
  tenantId: "demo-tenant",
  workspaceId: "demo-workspace",
  projectId: "default",
  name: policyPackBuyerLabel("healthcare-claims-v3", "3.4.1"),
  description: "Healthcare Claims pack",
  packType: "BuiltIn",
  distributionScope: "Platform",
  status: "Active",
  createdUtc: "2026-01-10T12:00:00.000Z",
  currentVersion: "3.4.1",
};

const effective: EffectivePolicyPackSet = {
  tenantId: "demo-tenant",
  workspaceId: "demo-workspace",
  projectId: "default",
  packs: [
    {
      policyPackId: selectedPack.policyPackId,
      name: selectedPack.name,
      version: "3.4.1",
      packType: "BuiltIn",
      contentJson: "{}",
    },
  ],
};

const effectiveContent: PolicyPackContentDocument = {
  complianceRuleIds: [],
  complianceRuleKeys: ["phi.minimization.intake"],
  alertRuleIds: [],
  compositeAlertRuleIds: [],
  advisoryDefaults: {},
  metadata: { ruleSetId: "healthcare-claims-v3" },
};

function buildModel(overrides: Partial<PolicyPacksPageViewModel> = {}): PolicyPacksPageViewModel {
  return {
    canMutatePacks: false,
    buyerPolishedShell: true,
    pageTab: "my-packs",
    setPageTab: vi.fn(),
    catalogItems: [],
    catalogLoading: false,
    catalogFailure: null,
    selectedCatalogEntryId: "",
    setSelectedCatalogEntryId: vi.fn(),
    refreshCatalog: vi.fn(async () => undefined),
    onCloneCatalogEntry: vi.fn(async () => undefined),
    workspaceSelectionItems: [],
    workspaceSelectionLoading: false,
    togglingAssignmentId: null,
    togglingOrganizationRequiredAssignmentId: null,
    onToggleWorkspaceSelection: vi.fn(async () => true),
    onToggleOrganizationRequired: vi.fn(async () => undefined),
    packs: [selectedPack],
    effective,
    effectiveContent,
    loading: false,
    lastRefreshedAt: new Date("2026-07-09T12:00:00.000Z"),
    failure: null,
    publishSuccessMessage: null,
    setPublishSuccessMessage: vi.fn(),
    name: "",
    setName: vi.fn(),
    description: "",
    setDescription: vi.fn(),
    packType: "",
    setPackType: vi.fn(),
    createJson: "{}",
    setCreateJson: vi.fn(),
    selectedPackId: selectedPack.policyPackId,
    setSelectedPackId: vi.fn(),
    publishVersion: "",
    setPublishVersion: vi.fn(),
    publishJson: "{}",
    setPublishJson: vi.fn(),
    assignVersion: "",
    setAssignVersion: vi.fn(),
    assignScopeLevel: "workspace",
    setAssignScopeLevel: vi.fn(),
    assignPinned: false,
    setAssignPinned: vi.fn(),
    packVersions: [],
    compareLeftId: "",
    setCompareLeftId: vi.fn(),
    compareRightId: "",
    setCompareRightId: vi.fn(),
    showVersionDiff: false,
    setShowVersionDiff: vi.fn(),
    verticalImportSlug: null,
    bundledPublishBlocked: false,
    load: vi.fn(async () => undefined),
    importVerticalPolicyPack: vi.fn(async () => undefined),
    onCreate: vi.fn(async () => undefined),
    onPublish: vi.fn(async () => undefined),
    onAssign: vi.fn(async () => undefined),
    compareLeftVersion: undefined,
    compareRightVersion: undefined,
    selectedPackSummary: selectedPack,
    syncPolicyContentJson: vi.fn(),
    ruleIdFromUrl: "",
    generatedRuleCount: 0,
    generatedValidationErrors: [],
    applyGeneratedPolicyPack: vi.fn(),
    openAuthoringWizardFromGenerator: vi.fn(),
    authoringWizardInputMode: "guided",
    authoringAdvancedOpen: false,
    setAuthoringAdvancedOpen: vi.fn(),
    authoringToolsOpen: false,
    setAuthoringToolsOpen: vi.fn(),
    onCreateFromGenerator: vi.fn(async () => undefined),
    pickedReviewId: "",
    setPickedReviewId: vi.fn(),
    ...overrides,
  };
}

vi.mock("./PolicyPacksCatalogSection", () => ({
  PolicyPacksCatalogSection: () => <div data-testid="policy-packs-catalog-stub">Catalog</div>,
}));

vi.mock("./PolicyPacksRegisteredListSection", () => ({
  PolicyPacksRegisteredListSection: () => <div data-testid="policy-packs-registered-stub">Registered</div>,
}));

vi.mock("./PolicyPacksAdvancedAuthoringPanel", () => ({
  PolicyPacksAdvancedAuthoringPanel: () => null,
}));

vi.mock("@/components/policy/PolicyPackImpactPreviewPanel", () => ({
  PolicyPackImpactPreviewPanel: () => null,
}));

describe("PolicyPacksPageView buyer-polished shell (GPP)", () => {
  it("renders skip link, first-viewport intro, and orientation after the packs body", () => {
    render(<PolicyPacksPageView model={buildModel()} />);

    expect(screen.getByRole("link", { name: GOVERNANCE_POLICY_PACKS_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${GOVERNANCE_POLICY_PACKS_PRIMARY_CONTENT_ID}`,
    );
    expect(screen.getByTestId("policy-packs-claim-discipline")).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 2, name: POLICY_PACKS_HUB_FOLLOW_UPS_TITLE })).toBeInTheDocument();
    expect(screen.getByTestId("governance-policy-packs-primary-content")).toHaveAttribute(
      "id",
      GOVERNANCE_POLICY_PACKS_PRIMARY_CONTENT_ID,
    );
    expect(screen.getByTestId("governance-policy-packs-first-viewport")).toBeInTheDocument();
    expect(screen.getByTestId("governance-policy-packs-intro")).toHaveTextContent(GOVERNANCE_POLICY_PACKS_PAGE_LEAD);
    expect(screen.getByTestId("governance-policy-packs-buyer-start-here-helper")).toHaveTextContent(
      GOVERNANCE_POLICY_PACKS_BUYER_START_HERE_HELPER,
    );

    const primary = screen.getByTestId("governance-policy-packs-primary-content");
    const orientation = screen.getByTestId("policy-packs-orientation-bottom");
    const registered = screen.getByTestId("policy-packs-registered-stub");

    expect(primary).toContainElement(orientation);
    expect(primary).toContainElement(registered);
    expect(registered.compareDocumentPosition(orientation) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it("surfaces header chrome, scope details, active pack summary, and enforced rules table", () => {
    render(<PolicyPacksPageView model={buildModel()} />);

    expect(screen.getByTestId("policy-pack-basis-status-banner")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Policy packs", level: 2 })).toBeInTheDocument();
    expect(screen.getByText(BUYER_POLICY_PACKS_PAGE_SUBTITLE)).toBeInTheDocument();
    expect(screen.queryByText(POLICY_PACKS_PAGE_SUBTITLE)).not.toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-claim-discipline").textContent).toContain(
      POLICY_PACKS_HUB_CLAIM_DISCIPLINE.slice(0, 40),
    );
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-refresh-button")).toBeInTheDocument();
    expect(screen.queryByTestId("policy-packs-scope-details")).toBeNull();
    expect(screen.queryByTestId("policy-packs-standards-vocabulary")).not.toBeInTheDocument();
    expect(screen.queryByTestId("pattern-library-policy-packs-vocabulary")).not.toBeInTheDocument();
    expect(screen.queryByTestId("policy-pack-detail-hub-vocabulary")).not.toBeInTheDocument();
    expect(screen.queryByTestId("governance-setup-config-hubs-vocabulary")).not.toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-active-pack-summary")).toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-enforced-rules-table")).toBeInTheDocument();
    expect(screen.getByText("PHI minimization on intake APIs")).toBeInTheDocument();
    expect(screen.queryByText(/Approval queue/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/Approval record/i)).not.toBeInTheDocument();
  });
});

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();
  const guidedWorkspace = {
    mode: "guided" as const,
    mounted: true,
    accountSyncState: "synced" as const,
    isWorkingMode: false,
    setAndPersist: vi.fn(),
  };

  return {
    ...actual,
    useWorkspaceMode: () => guidedWorkspace,
    useWorkspaceModeOrDefault: () => guidedWorkspace,
  };
});


