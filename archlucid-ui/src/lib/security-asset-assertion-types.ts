export type SecurityAssetAssertionStatus = "Active" | "Expired" | "Revoked";

export type SecurityAssetAssertionRow = {
  readonly assertionId: string;
  readonly cloudResourceId: string;
  readonly rationale: string;
  readonly evidenceReference: string | null;
  readonly expirationUtc: string;
  readonly status?: SecurityAssetAssertionStatus;
  readonly createdUtc: string;
  readonly updatedUtc: string;
};

export type SecurityAssetAssertionRenewRequest = {
  readonly expirationUtc: string;
  readonly approvedByActorKey: string;
};

export type SecurityAssetAssertionCreateRequest = {
  readonly cloudResourceId: string;
  readonly dataSensitivity: string;
  readonly regulatoryClass: string;
  readonly deploymentEnvironment: string;
  readonly businessCriticality: string;
  readonly isRevenueImpact: boolean;
  readonly isPatientImpact: boolean;
  readonly rationale: string;
  readonly evidenceReference?: string;
  readonly expirationUtc: string;
  readonly approvedByActorKey: string;
};