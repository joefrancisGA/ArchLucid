import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "architecture" as const }),
}));

import { ApiKeysHelpClaimDisciplineStrip } from "@/components/help/ApiKeysHelpClaimDisciplineStrip";
import { ArchitectureDraftsHelpClaimDisciplineStrip } from "@/components/help/ArchitectureDraftsHelpClaimDisciplineStrip";
import { AuditTrailHelpClaimDisciplineStrip } from "@/components/help/AuditTrailHelpClaimDisciplineStrip";
import { AzureBoardsHelpClaimDisciplineStrip } from "@/components/help/AzureBoardsHelpClaimDisciplineStrip";
import { AzurePermissionsHelpClaimDisciplineStrip } from "@/components/help/AzurePermissionsHelpClaimDisciplineStrip";
import { BillingAndPlansHelpClaimDisciplineStrip } from "@/components/help/BillingAndPlansHelpClaimDisciplineStrip";
import { CloudConnectionsHelpClaimDisciplineStrip } from "@/components/help/CloudConnectionsHelpClaimDisciplineStrip";
import { ComparisonReplayHelpClaimDisciplineStrip } from "@/components/help/ComparisonReplayHelpClaimDisciplineStrip";
import { ConfigurationReferenceHelpClaimDisciplineStrip } from "@/components/help/ConfigurationReferenceHelpClaimDisciplineStrip";
import { ConnectAwsSecurelyHelpClaimDisciplineStrip } from "@/components/help/ConnectAwsSecurelyHelpClaimDisciplineStrip";
import { ConnectAzureSecurelyHelpClaimDisciplineStrip } from "@/components/help/ConnectAzureSecurelyHelpClaimDisciplineStrip";
import { ConnectGcpSecurelyHelpClaimDisciplineStrip } from "@/components/help/ConnectGcpSecurelyHelpClaimDisciplineStrip";
import { ConnectionStatusHelpClaimDisciplineStrip } from "@/components/help/ConnectionStatusHelpClaimDisciplineStrip";

const STRIP_CASES = [
  {
    defectId: "ASPECTS-FE-D-46014",
    Strip: ApiKeysHelpClaimDisciplineStrip,
    testId: "help-api-keys-claim-discipline-strip",
    heading: "What this guide is not",
  },
  {
    defectId: "ASPECTS-FE-D-46016",
    Strip: ArchitectureDraftsHelpClaimDisciplineStrip,
    testId: "help-architecture-drafts-claim-discipline-strip",
    heading: "What this guide is not",
  },
  {
    defectId: "ASPECTS-FE-D-46022",
    Strip: AuditTrailHelpClaimDisciplineStrip,
    testId: "help-audit-trail-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46026",
    Strip: AzureBoardsHelpClaimDisciplineStrip,
    testId: "help-azure-boards-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46028",
    Strip: AzurePermissionsHelpClaimDisciplineStrip,
    testId: "help-azure-permissions-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46032",
    Strip: BillingAndPlansHelpClaimDisciplineStrip,
    testId: "help-billing-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46039",
    Strip: CloudConnectionsHelpClaimDisciplineStrip,
    testId: "help-cloud-connections-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46040",
    Strip: ComparisonReplayHelpClaimDisciplineStrip,
    testId: "help-comparison-replay-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46042",
    Strip: ConfigurationReferenceHelpClaimDisciplineStrip,
    testId: "help-configuration-reference-claim-discipline-strip",
    heading: "What this guide is not",
  },
  {
    defectId: "ASPECTS-FE-D-46043",
    Strip: ConnectAwsSecurelyHelpClaimDisciplineStrip,
    testId: "help-connect-aws-securely-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46045",
    Strip: ConnectAzureSecurelyHelpClaimDisciplineStrip,
    testId: "help-connect-azure-securely-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46047",
    Strip: ConnectGcpSecurelyHelpClaimDisciplineStrip,
    testId: "help-connect-gcp-securely-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46049",
    Strip: ConnectionStatusHelpClaimDisciplineStrip,
    testId: "help-connection-status-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
] as const;

describe("loop21 help claim-discipline strips (TB-2092 landmark naming)", () => {
  it.each(STRIP_CASES)("$defectId names the complementary aside with an h2", ({ Strip, testId, heading }) => {
    render(<Strip />);

    const aside = screen.getByTestId(testId);
    expect(aside.tagName).toBe("ASIDE");
    expect(aside).toHaveAttribute("aria-labelledby");
    expect(screen.getByRole("heading", { level: 2, name: heading })).toBeInTheDocument();
  });
});