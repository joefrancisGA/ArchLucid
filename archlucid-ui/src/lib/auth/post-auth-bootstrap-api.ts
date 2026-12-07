import { mergeRegistrationScopeForProxy } from "@/lib/proxy-fetch-registration-scope";

export type PostAuthBootstrapDestination =
  | "AcceptInvitation"
  | "SelectWorkspace"
  | "ResumeWorkflow"
  | "CreateWorkspace"
  | "NoAccess"
  | "Complete";

export type PostAuthBootstrapStatusResponse = {
  destination: PostAuthBootstrapDestination;
  pendingInvitations: ReadonlyArray<{
    invitationId: string;
    label: string;
    maskedInvitedEmail?: string | null;
    requiresEmailMismatchConfirmation?: boolean;
    confirmationMessage?: string | null;
  }>;
  workspaces: ReadonlyArray<{ tenantId: string; workspaceId: string; workspaceName: string }>;
  resumePath?: string | null;
  duplicateOrganization?: {
    detected: boolean;
    accessRequestRecommended: boolean;
    customerMessage: string;
  } | null;
  canCreateWorkspace: boolean;
  denialReason?: string | null;
};

export type PostAuthBootstrapSessionResponse = {
  accessToken: string;
  tokenType: string;
  expiresInSeconds: number;
  redirectPath: string;
};

export type PostAuthCreateWorkspaceBody = {
  workspaceName: string;
  organizationName: string;
  dataRegion?: string;
  industryVertical?: string;
  industryVerticalOther?: string;
  termsAccepted: boolean;
  includeDemoSeed: boolean;
  invitationToken?: string | null;
};

export async function fetchPostAuthBootstrapStatus(
  returnUrl?: string,
  invitationToken?: string | null,
): Promise<PostAuthBootstrapStatusResponse> {
  const params = new URLSearchParams();

  if (returnUrl) {
    params.set("returnUrl", returnUrl);
  }

  if (invitationToken) {
    params.set("invitationToken", invitationToken);
  }

  const query = params.size > 0 ? `?${params.toString()}` : "";
  const response = await fetch(
    `/api/proxy/v1/auth/bootstrap/status${query}`,
    mergeRegistrationScopeForProxy({
      headers: { Accept: "application/json" },
    }),
  );

  if (!response.ok) {
    throw new Error("bootstrap_status_failed");
  }

  const payload = (await response.json()) as PostAuthBootstrapStatusResponse;

  return payload;
}

function workspaceCreationTransportFailure(): {
  succeeded: false;
  customerMessage: string;
} {
  return {
    succeeded: false,
    customerMessage: "Workspace creation could not be completed.",
  };
}

async function fetchBootstrapMutation(url: string, init: RequestInit): Promise<Response | null> {
  try {
    return await fetch(url, init);
  } catch {
    // PostAuthBootstrapClient awaits these helpers with no catch. A rejected fetch
    // leaves the button pending and never shows the failure copy.
    return null;
  }
}

async function readBootstrapMutationJson<T>(response: Response): Promise<T | null> {
  try {
    return (await response.json()) as T;
  } catch {
    // A 200 with truncated or non-JSON body is the same class as a rejected fetch:
    // the bootstrap page must show failure copy instead of staying pending.
    return null;
  }
}

export async function createPostAuthWorkspace(
  body: PostAuthCreateWorkspaceBody,
): Promise<{
  succeeded: boolean;
  customerMessage?: string | null;
  onboardingPath?: string | null;
  session?: PostAuthBootstrapSessionResponse | null;
  duplicateOrganization?: PostAuthBootstrapStatusResponse["duplicateOrganization"];
}> {
  const response = await fetchBootstrapMutation(
    "/api/proxy/v1/auth/bootstrap/workspaces",
    mergeRegistrationScopeForProxy({
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify(body),
    }),
  );

  if (response === null || !response.ok) {
    return workspaceCreationTransportFailure();
  }

  const payload = await readBootstrapMutationJson<{
    succeeded: boolean;
    customerMessage?: string | null;
    onboardingPath?: string | null;
    session?: PostAuthBootstrapSessionResponse | null;
    duplicateOrganization?: PostAuthBootstrapStatusResponse["duplicateOrganization"];
  }>(response);

  if (payload === null) {
    return workspaceCreationTransportFailure();
  }

  return payload;
}

export async function acceptPostAuthInvitation(
  invitationId: string,
  invitationToken: string | null,
  returnUrl?: string,
  confirmEmailMismatch = false,
): Promise<PostAuthBootstrapSessionResponse | null> {
  const query = returnUrl ? `?returnUrl=${encodeURIComponent(returnUrl)}` : "";
  const response = await fetchBootstrapMutation(
    `/api/proxy/v1/auth/bootstrap/invitations/accept${query}`,
    mergeRegistrationScopeForProxy({
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ invitationId, invitationToken, confirmEmailMismatch }),
    }),
  );

  if (response === null || !response.ok) {
    return null;
  }

  return readBootstrapMutationJson<PostAuthBootstrapSessionResponse>(response);
}

export async function selectPostAuthWorkspace(
  tenantId: string,
  workspaceId: string,
  returnUrl?: string,
): Promise<PostAuthBootstrapSessionResponse | null> {
  const query = returnUrl ? `?returnUrl=${encodeURIComponent(returnUrl)}` : "";
  const response = await fetchBootstrapMutation(
    `/api/proxy/v1/auth/bootstrap/workspaces/select${query}`,
    mergeRegistrationScopeForProxy({
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ tenantId, workspaceId }),
    }),
  );

  if (response === null || !response.ok) {
    return null;
  }

  return readBootstrapMutationJson<PostAuthBootstrapSessionResponse>(response);
}

export async function initiatePostAuthAccessRequest(message?: string): Promise<boolean> {
  const response = await fetchBootstrapMutation(
    "/api/proxy/v1/auth/bootstrap/access-request",
    mergeRegistrationScopeForProxy({
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ message }),
    }),
  );

  if (response === null) {
    return false;
  }

  return response.status === 202;
}
