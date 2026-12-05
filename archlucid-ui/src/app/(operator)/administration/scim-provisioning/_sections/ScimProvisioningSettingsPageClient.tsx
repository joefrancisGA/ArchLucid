"use client";

import { tryCopyText } from "@/lib/try-copy-text";
import { cn } from "@/lib/utils";
import Link from "next/link";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { usePathname } from "next/navigation";

import { ScimProvisioningSettingsBuyerChrome } from "@/app/(operator)/administration/scim-provisioning/_sections/ScimProvisioningSettingsBuyerChrome";
import { AuthBetaReadinessInviteCallout } from "@/app/(operator)/administration/users/_sections/AuthBetaReadinessInviteCallout";
import { OperatorMutationInlineError } from "@/components/operator/OperatorMutationInlineError";
import { OperatorSuccessCallout } from "@/components/operator/OperatorSuccessCallout";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { ScimIdentityProvidersVocabularyRail } from "@/components/ScimIdentityProvidersVocabularyRail";

import { PageContextualHelpButton } from "@/components/usability/PageContextualHelpButton";
import { ScimProvisioningSettingsEvidenceOrientationStrip } from "@/components/evidence-orientation/registry/claim-and-sources-strips";
import { ScimProvisioningCreateConfirmDialog } from "@/app/(operator)/administration/scim-provisioning/_sections/ScimProvisioningCreateConfirmDialog";
import { ScimProvisioningRevokeConfirmDialog } from "@/app/(operator)/administration/scim-provisioning/_sections/ScimProvisioningRevokeConfirmDialog";
import {
  ScimProvisioningActiveTokensTable,
  type ScimTokenSummary,
  type ScimTokensLoadState,
} from "@/app/(operator)/administration/scim-provisioning/_sections/ScimProvisioningActiveTokensTable";
import {
  ScimProvisioningIssueTokenSection,
  type ScimTokenIssueResponse,
  type VerifyState,
} from "@/app/(operator)/administration/scim-provisioning/_sections/ScimProvisioningIssueTokenSection";
import { OPERATOR_LAYOUT, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import { mergeRegistrationScopeForProxy } from "@/lib/proxy-fetch-registration-scope";
import {
  classifyScimBaseUrl,
  SCIM_SERVICE_PROVIDER_CONFIG_PATH,
  type ScimBaseUrlClassification,
} from "@/lib/scim-provisioning-base-url";
import {
  SCIM_IDENTITY_PROVIDERS_HREF,
  SCIM_PROVISIONING_PAGE_REASSURANCE,
  SCIM_PROVISIONING_PAGE_TITLE,
  SCIM_PROVISIONING_BUYER_START_HERE_HELPER,
  SCIM_PROVISIONING_FIRST_VIEWPORT_TEST_ID,
  SCIM_PROVISIONING_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  SCIM_PROVISIONING_PAGE_LEAD,
  SCIM_PROVISIONING_PRIMARY_CONTENT_ID,
  SCIM_PROVISIONING_SKIP_LINK_LABEL,
  SCIM_PROVISIONING_SKIP_TARGET_ID,
  SCIM_PROVISIONING_START_HERE_CARD_TITLE,
  SCIM_SSO_CONTEXT_NOTE_LINK,
  SCIM_SSO_CONTEXT_NOTE_PREFIX,
  SCIM_SSO_CONTEXT_NOTE_SUFFIX,
  SCIM_TOKEN_COPIED_ACTION,
  SCIM_BASE_URL_COPIED_ACTION,
  SCIM_TOKENS_LOAD_BLOCKED,
  SCIM_TOKENS_LOAD_FAILED,
  SCIM_VERIFY_MISSING_TOKEN,
  SCIM_VERIFY_STATUS_VERIFIED,
  SCIM_VERIFYING_ACTION,
  scimProvisioningPageSubtitle,
} from "@/lib/scim-provisioning-page-copy";
import { SCIM_PROVISIONING_CLAIM_DISCIPLINE } from "@/lib/scim-provisioning-evidence-copy";
import {
  SCIM_TOKEN_CREATE_FAILED_MESSAGE,
  SCIM_TOKEN_CREATED_SUCCESS_MESSAGE,
  SCIM_TOKEN_REVOKE_FAILED_MESSAGE,
  SCIM_TOKEN_REVOKED_SUCCESS_MESSAGE,
} from "@/lib/admin-integration-mutation-outcome-copy";
import {
  buildScimVerifyFailureDetails,
  buildScimVerifyFailureMessage,
} from "@/lib/scim-provisioning-verify-present";
import {
  resolveScimIssueTokenEmphasizedStepId,
  resolveScimIssueTokenSteps,
} from "@/lib/scim-issue-token-checklist";
import {
  parseScimTokenCreateOpenFromSearch,
  parseScimTokenRevokeIdFromSearch,
  scimProvisioningTokenHrefFromSearch,
} from "@/lib/administration/scim-provisioning-token-url";
import { SCIM_PROVISIONING_CANONICAL_PATH } from "@/lib/scim-provisioning-evidence-copy";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";

const tokensPath = "/api/proxy/v1/admin/scim/tokens";

/** SCIM inbound provisioning administration — token lifecycle and connectivity verification. */
export function ScimProvisioningSettingsPageClient() {
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const pathname = usePathname() ?? SCIM_PROVISIONING_CANONICAL_PATH;

  const [state, setState] = useState<ScimTokensLoadState>({ status: "idle" });
  const [scimBaseUrlClassification, setScimBaseUrlClassification] = useState<ScimBaseUrlClassification | null>(
    null,
  );
  const [issuedToken, setIssuedToken] = useState<ScimTokenIssueResponse | null>(null);
  const [setupSessionToken, setSetupSessionToken] = useState<string | null>(null);
  const [manualVerifyToken, setManualVerifyToken] = useState("");
  const [verifyState, setVerifyState] = useState<VerifyState>({ status: "idle" });
  const [issuing, setIssuing] = useState(false);
  const [revokingId, setRevokingId] = useState<string | null>(null);
  const [pendingRevoke, setPendingRevokeState] = useState<ScimTokenSummary | null>(null);
  const [pendingCreate, setPendingCreateState] = useState(false);
  const pendingCreateRef = useRef(false);
  const pendingRevokeIdRef = useRef<string | null>(null);
  pendingCreateRef.current = pendingCreate;
  pendingRevokeIdRef.current = pendingRevoke?.id ?? null;

  const syncScimTokenUrl = useCallback(
    (createOpen: boolean, revokeTokenId: string | null) => {
      commitHrefIfChanged(
        scimProvisioningTokenHrefFromSearch(
          readWindowLocationSearch(),
          { createOpen, revokeTokenId },
          pathname,
        ),
        { notify: false },
      );
    },
    [pathname],
  );

  const setPendingCreate = useCallback(
    (value: boolean) => {
      if (pendingCreateRef.current === value) {
        return;
      }

      pendingCreateRef.current = value;
      setPendingCreateState(value);
      syncScimTokenUrl(value, pendingRevokeIdRef.current);
    },
    [syncScimTokenUrl],
  );

  const setPendingRevoke = useCallback(
    (value: ScimTokenSummary | null) => {
      const nextId = value?.id ?? null;

      if (pendingRevokeIdRef.current === nextId) {
        return;
      }

      pendingRevokeIdRef.current = nextId;
      setPendingRevokeState(value);
      syncScimTokenUrl(pendingCreateRef.current, nextId);
    },
    [syncScimTokenUrl],
  );

  const [copiedBaseUrl, setCopiedBaseUrl] = useState(false);
  const [copiedToken, setCopiedToken] = useState(false);
  const [clipboardError, setClipboardError] = useState<string | null>(null);
  const [statusAnnouncement, setStatusAnnouncement] = useState("");
  const [mutationSuccessMessage, setMutationSuccessMessage] = useState<string | null>(null);
  const [mutationErrorMessage, setMutationErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    if (typeof window !== "undefined") {
      setScimBaseUrlClassification(classifyScimBaseUrl(window.location.origin));
    }
  }, []);

  const scimBaseUrl = scimBaseUrlClassification?.url ?? "";

  const load = useCallback(async () => {
    setState({ status: "loading" });

    try {
      const response = await fetch(
        tokensPath,
        mergeRegistrationScopeForProxy({ headers: { Accept: "application/json" }, cache: "no-store" }),
      );

      if (!response.ok) {
        setState({
          status: "blocked",
          message:
            response.status === 401 || response.status === 403
              ? SCIM_TOKENS_LOAD_BLOCKED
              : SCIM_TOKENS_LOAD_FAILED,
        });

        return;
      }

      const payload = (await response.json()) as { tokens?: ScimTokenSummary[] };
      setState({ status: "ready", tokens: payload.tokens ?? [] });
    } catch {
      setState({ status: "blocked", message: SCIM_TOKENS_LOAD_FAILED });
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    const syncCreateFromUrl = (): void => {
      const nextCreate = parseScimTokenCreateOpenFromSearch(
        new URLSearchParams(window.location.search).get("scimCreate"),
      );

      if (pendingCreateRef.current === nextCreate) {
        return;
      }

      pendingCreateRef.current = nextCreate;
      setPendingCreateState(nextCreate);
    };

    syncCreateFromUrl();
    window.addEventListener("popstate", syncCreateFromUrl);

    return () => {
      window.removeEventListener("popstate", syncCreateFromUrl);
    };
  }, []);

  useEffect(() => {
    const syncPendingRevokeFromUrl = (): void => {
      const revokeId = parseScimTokenRevokeIdFromSearch(
        new URLSearchParams(window.location.search).get("scimRevokeId"),
      );

      if (revokeId.length === 0) {
        if (pendingRevokeIdRef.current === null) {
          return;
        }

        pendingRevokeIdRef.current = null;
        setPendingRevokeState(null);

        return;
      }

      if (state.status !== "ready") {
        return;
      }

      const token = state.tokens.find((row) => row.id === revokeId);

      if (token === undefined || pendingRevokeIdRef.current === revokeId) {
        return;
      }

      pendingRevokeIdRef.current = revokeId;
      setPendingRevokeState(token);
    };

    syncPendingRevokeFromUrl();
    window.addEventListener("popstate", syncPendingRevokeFromUrl);

    return () => {
      window.removeEventListener("popstate", syncPendingRevokeFromUrl);
    };
  }, [state]);

  const clearSetupSession = useCallback(() => {
    setIssuedToken(null);
    setSetupSessionToken(null);
    setManualVerifyToken("");
    setCopiedToken(false);
    setClipboardError(null);
    setVerifyState({ status: "idle" });
  }, []);

  const createToken = useCallback(async () => {
    if (issuing || issuedToken !== null) {
      return;
    }

    setIssuing(true);
    setVerifyState({ status: "idle" });
    setMutationErrorMessage(null);
    setMutationSuccessMessage(null);

    try {
      const response = await fetch(
        tokensPath,
        mergeRegistrationScopeForProxy({ method: "POST", headers: { Accept: "application/json" } }),
      );

      if (!response.ok) {
        setMutationErrorMessage(SCIM_TOKEN_CREATE_FAILED_MESSAGE);

        return;
      }

      const payload = (await response.json()) as ScimTokenIssueResponse;
      setIssuedToken(payload);
      setSetupSessionToken(payload.plaintextToken);
      setManualVerifyToken("");
      setStatusAnnouncement(SCIM_TOKEN_CREATED_SUCCESS_MESSAGE);
      setMutationSuccessMessage(SCIM_TOKEN_CREATED_SUCCESS_MESSAGE);
      await load();
    } catch {
      setMutationErrorMessage("Could not confirm the SCIM token was created. Refresh the token list before trying again.");
    } finally {
      setIssuing(false);
      setPendingCreate(false);
    }
  }, [issuedToken, issuing, load]);

  const verifyTokenValue = useMemo(() => {
    if (setupSessionToken !== null && setupSessionToken.trim().length > 0) {
      return setupSessionToken.trim();
    }

    return manualVerifyToken.trim();
  }, [manualVerifyToken, setupSessionToken]);

  const verifyConnection = useCallback(async () => {
    if (verifyTokenValue.length === 0) {
      setVerifyState({ status: "failed", message: SCIM_VERIFY_MISSING_TOKEN });
      setStatusAnnouncement(SCIM_VERIFY_MISSING_TOKEN);

      return;
    }

    setVerifyState({ status: "checking" });
    setStatusAnnouncement(SCIM_VERIFYING_ACTION);

    try {
      const response = await fetch(
        SCIM_SERVICE_PROVIDER_CONFIG_PATH,
        mergeRegistrationScopeForProxy({
          headers: {
            Accept: "application/scim+json, application/json",
            Authorization: `Bearer ${verifyTokenValue}`,
          },
          cache: "no-store",
        }),
      );

      if (!response.ok) {
        const details = buildScimVerifyFailureDetails(response.status);
        const message = buildScimVerifyFailureMessage();
        setVerifyState({ status: "failed", message, httpStatus: details.httpStatus });
        setStatusAnnouncement(message);

        return;
      }

      setVerifyState({ status: "verified" });
      setStatusAnnouncement(SCIM_VERIFY_STATUS_VERIFIED);
    } catch {
      const message = buildScimVerifyFailureMessage();
      setVerifyState({ status: "failed", message });
      setStatusAnnouncement(message);
    }
  }, [verifyTokenValue]);

  const revokeToken = useCallback(
    async (tokenId: string) => {
      setRevokingId(tokenId);
      setMutationErrorMessage(null);
      setMutationSuccessMessage(null);

      try {
        const response = await fetch(
          `${tokensPath}/${encodeURIComponent(tokenId)}`,
          mergeRegistrationScopeForProxy({ method: "DELETE" }),
        );

        if (!response.ok) {
          setMutationErrorMessage(SCIM_TOKEN_REVOKE_FAILED_MESSAGE);

          return;
        }

        setStatusAnnouncement(SCIM_TOKEN_REVOKED_SUCCESS_MESSAGE);
        setMutationSuccessMessage(SCIM_TOKEN_REVOKED_SUCCESS_MESSAGE);
        await load();
      } catch {
        setMutationErrorMessage("Could not confirm the SCIM token was revoked. Refresh the token list before trying again.");
      } finally {
        setRevokingId(null);
        setPendingRevoke(null);
      }
    },
    [load],
  );

  const copyScimBaseUrl = useCallback(async () => {
    if (scimBaseUrl.length === 0) {
      return;
    }

    setClipboardError(null);
    setStatusAnnouncement("");
    if (!(await tryCopyText(scimBaseUrl))) {
      setCopiedBaseUrl(false);
      setClipboardError("Could not copy the SCIM base URL. Copy it manually from the URL field.");
      return;
    }
    setCopiedBaseUrl(true);
    setStatusAnnouncement(SCIM_BASE_URL_COPIED_ACTION);
    window.setTimeout(() => setCopiedBaseUrl(false), 2000);
  }, [scimBaseUrl]);

  const copyIssuedToken = useCallback(async () => {
    if (issuedToken === null) {
      return;
    }

    setClipboardError(null);
    setStatusAnnouncement("");
    if (!(await tryCopyText(issuedToken.plaintextToken))) {
      setCopiedToken(false);
      setClipboardError("Could not copy the token. Copy it manually from the token field.");
      return;
    }
    setCopiedToken(true);
    setStatusAnnouncement(SCIM_TOKEN_COPIED_ACTION);
    window.setTimeout(() => setCopiedToken(false), 2000);
  }, [issuedToken]);

  const scimBaseUrlCopyDisabled =
    scimBaseUrl.length === 0 ||
    (scimBaseUrlClassification?.requiresExternalReachabilityWarning ?? false);
  const scimIssueChecklistInput = {
    baseUrlReady: scimBaseUrl.length > 0 && !scimBaseUrlCopyDisabled,
    tokenIssued: issuedToken !== null,
    verifyComplete: verifyState.status === "verified",
  };
  const scimIssueSteps = resolveScimIssueTokenSteps(scimIssueChecklistInput);
  const scimIssueEmphasizedStepId = resolveScimIssueTokenEmphasizedStepId(scimIssueChecklistInput);

  return (
    <OperatorPageContainer
      variant="settings"
      className={OPERATOR_LAYOUT.sectionStack}
      data-testid="scim-provisioning-settings-page"
    >
      <a
        href={`#${SCIM_PROVISIONING_SKIP_TARGET_ID}`}
        className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
      >
        {SCIM_PROVISIONING_SKIP_LINK_LABEL}
      </a>

      <div
        id={SCIM_PROVISIONING_PRIMARY_CONTENT_ID}
        data-testid={SCIM_PROVISIONING_PRIMARY_CONTENT_ID}
        className={cn("scroll-mt-24", OPERATOR_LAYOUT.sectionStack)}
      >
        <OperatorPageHeader
          navHref="/administration/scim-provisioning"
          title={SCIM_PROVISIONING_PAGE_TITLE}
          subtitle={scimProvisioningPageSubtitle(buyerPolishedShell)}
          titleTestId="scim-provisioning-page-title"
          claimDiscipline={SCIM_PROVISIONING_CLAIM_DISCIPLINE}
          claimDisciplineTestId={SCIM_PROVISIONING_HEADER_CLAIM_DISCIPLINE_TEST_ID}
          actions={buyerPolishedShell ? null : <PageContextualHelpButton />}
        />

        <AuthBetaReadinessInviteCallout diagnosticsHref="/administration/identity-providers/diagnostics" />

        <div
          id={SCIM_PROVISIONING_SKIP_TARGET_ID}
          data-testid={SCIM_PROVISIONING_FIRST_VIEWPORT_TEST_ID}
          className={cn(
            "scroll-mt-24 border-b border-neutral-200 pb-6 dark:border-neutral-800",
            OPERATOR_LAYOUT.sectionStack,
          )}
        >
          {buyerPolishedShell ? (
            <div className="space-y-4" data-testid="scim-provisioning-buyer-first-viewport-intro">
              <p
                className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
                data-testid="scim-provisioning-intro"
              >
                {SCIM_PROVISIONING_PAGE_LEAD}
              </p>
              <section
                className="space-y-2 rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
                data-testid="scim-provisioning-start-here-panel"
                aria-labelledby="scim-provisioning-start-here-heading"
              >
                <h2
                  id="scim-provisioning-start-here-heading"
                  className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
                >
                  {SCIM_PROVISIONING_START_HERE_CARD_TITLE}
                </h2>
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="scim-provisioning-buyer-start-here-helper"
                >
                  {SCIM_PROVISIONING_BUYER_START_HERE_HELPER}
                </p>
              </section>
            </div>
          ) : null}

          {!buyerPolishedShell ? (
            <ScimIdentityProvidersVocabularyRail currentSurfaceId="scim-provisioning" />
          ) : null}

          <p
            className={cn(
              "m-0 rounded-lg border border-neutral-200 bg-neutral-50/70 px-4 py-3 text-al-text-primary dark:border-neutral-800 dark:bg-neutral-900/40",
              OPERATOR_TYPOGRAPHY.body,
            )}
            data-testid="scim-provisioning-reassurance"
          >
            {SCIM_PROVISIONING_PAGE_REASSURANCE}
          </p>

          <p className="sr-only" role="status" aria-live="polite" aria-atomic="true">
            {statusAnnouncement}
          </p>

          {mutationSuccessMessage !== null ? (
            <OperatorSuccessCallout message={mutationSuccessMessage} testId="scim-mutation-success-callout" />
          ) : null}

          {clipboardError !== null ? (
            <OperatorMutationInlineError message={clipboardError} testId="scim-clipboard-error" />
          ) : null}
          {mutationErrorMessage !== null ? (
            <OperatorMutationInlineError message={mutationErrorMessage} testId="scim-mutation-inline-error" />
          ) : null}

          {!buyerPolishedShell ? (
            <ScimProvisioningIssueTokenSection
              scimBaseUrlClassification={scimBaseUrlClassification}
              scimBaseUrl={scimBaseUrl}
              issuedToken={issuedToken}
              setupSessionToken={setupSessionToken}
              manualVerifyToken={manualVerifyToken}
              verifyState={verifyState}
              issuing={issuing}
              copiedBaseUrl={copiedBaseUrl}
              copiedToken={copiedToken}
              scimIssueSteps={scimIssueSteps}
              scimIssueEmphasizedStepId={scimIssueEmphasizedStepId}
              onCopyScimBaseUrl={() => void copyScimBaseUrl()}
              onRequestCreate={() => setPendingCreate(true)}
              onCopyIssuedToken={() => void copyIssuedToken()}
              onClearSetupSession={clearSetupSession}
              onManualVerifyTokenChange={(value) => {
                setManualVerifyToken(value);
                setVerifyState({ status: "idle" });
              }}
              onVerifyConnection={() => void verifyConnection()}
            />
          ) : null}

          <ScimProvisioningActiveTokensTable
            state={state}
            revokingId={revokingId}
            hideRevokeActions={buyerPolishedShell}
            onRequestRevoke={setPendingRevoke}
          />

          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)} data-testid="scim-sso-context-note">
            {SCIM_SSO_CONTEXT_NOTE_PREFIX}{" "}
            <Link className={OPERATOR_LINK.nav} href={SCIM_IDENTITY_PROVIDERS_HREF}>
              {SCIM_SSO_CONTEXT_NOTE_LINK}
            </Link>{" "}
            {SCIM_SSO_CONTEXT_NOTE_SUFFIX}
          </p>
        </div>

        {buyerPolishedShell ? (
          <ScimProvisioningSettingsBuyerChrome />
        ) : (
          <div data-testid="scim-provisioning-orientation-bottom">
            <ScimProvisioningSettingsEvidenceOrientationStrip />
          </div>
        )}
      </div>

      <ScimProvisioningCreateConfirmDialog
        open={pendingCreate}
        busy={issuing}
        onCancel={() => {
          setPendingCreate(false);
        }}
        onConfirm={() => {
          void createToken();
        }}
      />

      <ScimProvisioningRevokeConfirmDialog
        open={pendingRevoke !== null}
        busy={revokingId !== null}
        onCancel={() => {
          setPendingRevoke(null);
        }}
        onConfirm={() => {
          if (pendingRevoke !== null) {
            void revokeToken(pendingRevoke.id);
          }
        }}
      />
    </OperatorPageContainer>
  );
}
