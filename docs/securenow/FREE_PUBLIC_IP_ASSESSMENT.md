# SecureNow free public IP assessment

The first increment adds a read-only inventory assessment at
`GET /v1/securenow/free/public-ip-assessment/{snapshotId}`. It accepts a
known Azure inventory snapshot in the current tenant, workspace and project.
Optional `page` and `pageSize` parameters default to 1 and 50. Page size is
limited to 200. This increment does not onboard tenants or collect snapshots.

The same preview grant allows a download from
`GET /v1/securenow/free/architecture-diagram/{snapshotId}`. It returns only the
full-inventory Mermaid diagram using the standard diagram visibility rules.
Other modes, fallback selectors and filter overrides are not accepted.
Neither endpoint grants access to paid reports, broader diagram views or
remediation. The diagram describes stored inventory, not live reachability.

## Access

The route is off by default and is not part of the published OpenAPI
contract. For a controlled local deployment, set
`SecureNow:FreePublicIpAssessment:Enabled` and populate
`SecureNow:FreePublicIpAssessment:AllowedScopes` with explicit
`TenantId`, `WorkspaceId` and `ProjectId` entries. An authenticated
`ReadAuthority` request must use the SecureNow product line. On a dual
deployment, select it using `X-ArchLucid-Product-Line: security`.
These configuration grants are independent of paid architecture-review and
SecureNow entitlements. No tenant tier or marketplace plan is modified.

## Interpreting the assessment

- `attached` identifies a direct attachment recorded in the inventory graph.
  `noAttachmentObserved` means the capture did not record an attachment, not
  that the current Azure resource is proven to be detached. Partial captures,
  redacted data and unresolved or ambiguous attachments can yield `unknown`.
- `restrictiveControlPresent` means the attached resource has a stored
  restriction such as disabled public network access or a recorded inbound
  deny rule on its NIC/subnet NSG. It does not resolve rule precedence,
  effective flow or firewall behavior. Otherwise an attachment is
  `insufficientEvidence` for an intended reachability claim.
- `observedReachability` is always `notAssessed`. The service runs no
  traffic probes, sends no requests to the IPs and performs no remediation.
  The capture timestamp describes the inventory, not a traffic observation.
- Evidence citations use the enclosing snapshot ID and inventory resource row
  IDs. The response contains no attack paths, ranks, verification records,
  Defender or identity detail, tags, raw source URLs, or rule text.

## Customer-facing preview

In a controlled deployment, set the **UI server** environment variable
`SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_UI_ENABLED=true` in addition to the API
configuration above. With the UI variable unset, the page returns Not Found.
The UI flag shows the page only in the SecureNow shell. It does not grant
access to a snapshot or change the underlying API grant.

Share `/security/public-ip-assessment` directly with the preview participant.
There is no sidebar entry. Sign into SecureNow, select the granted workspace
and project, then enter a known Azure inventory snapshot ID. A direct link may
include `?snapshotId=<uuid>`. The page uses the ordinary authenticated UI proxy
and requests up to 50 records at a time. A missing snapshot and an ungranted
scope display the same unavailable state.

To opt the preview into diagrams, also set
`SecureNow:FreePublicIpAssessment:EnableFullArchitectureDiagram=true` on the API
and `SECURENOW_FREE_ARCHITECTURE_DIAGRAM_UI_ENABLED=true` on the UI server.
After loading the assessment, choose **View full architecture diagram** to
open the recorded diagram on the page, or **Download full architecture diagram**
to save the Mermaid source for that same snapshot. The viewer supports zoom,
pan and fullscreen. Capture gaps remain visible alongside the diagram. Hiding
the view or changing scope cancels an active view request. An IP-only preview
is unchanged.

Under **Evidence references**, compare the inventory row IDs with the
enclosing **Snapshot reference**. A row can have more than one citation. The
recorded restrictions are configuration evidence only and do not demonstrate
effective allow or deny behavior. The browser proxy uses only the participant's bearer or HttpOnly session for
these two free-preview routes. It does not attach a shared host API key or
bearer. In production, scope comes from that bearer, without a host-scope
fallback. Production participants need a session with tenant, workspace and
project scope claims. Ordinary authenticated routes retain their existing
behavior.

## Browser fixture checks

Run the dedicated SecureNow Free browser suite from `archlucid-ui`:

```bash
npx playwright test -c playwright.securenow-free.mock.config.ts
```

The suite uses the existing mock API server and synthetic inventory only. It
checks public-IP evidence disclosures, real Mermaid rendering, a download of
the same full-diagram source, and removal of a rendered diagram after a
revoked-grant response. Preview flags are enabled only in this test host.
Traces are disabled. `MOCK_E2E_SKIP_NEXT_BUILD=1` requires a compatible existing
standalone build; `MOCK_E2E_REUSE_SERVER=1` can reuse a locally prepared preview.
The dedicated `*.browser.ts` test is selected by this config, leaving ordinary
mock-suite discovery unchanged.

These browser fixtures do not establish API authorization or deployed-session
compatibility. Keep the signed-JWT API boundary test for free reads, premium
denial, cross-scope denial and revocation. Before public release, verify a real
participant session in the intended deployment and complete onboarding and
licensing integration.

### Prepared standalone handoff

Use a prepared `archlucid-ui/.next/standalone/server.js` with its matching static and public assets. Record the exact checkout/build SHA and Playwright browser version. Build for `NEXT_PUBLIC_ARCHLUCID_PRODUCT=security`; that public setting belongs to the build, not just to the runtime shell. Keep the mock backend on loopback and use synthetic inventory only.

Run from `archlucid-ui`:

```sh
MOCK_E2E_SKIP_NEXT_BUILD=1 npx playwright test -c playwright.securenow-free.mock.config.ts
SECURENOW_FREE_BROWSER_IP_ONLY=1 MOCK_E2E_SKIP_NEXT_BUILD=1 \
  npx playwright test -c playwright.securenow-free.mock.config.ts
```

The first invocation selects the two diagram-enabled cases. The second omits the diagram feature at the server and selects only the IP-only case, which requires citations to remain accessible and no diagram request. If reusing an already listening host, set `MOCK_E2E_REUSE_SERVER=1` only after verifying the host belongs to that checkout and was started with the selected feature values. Restart it between flag modes. The checked-in launcher sets the server values when it starts the host itself.

Keep these evidence types separate. The client-only Chromium pass verifies the production React page behavior against fixture responses. The prepared standalone pass additionally covers the Next operator shell. Neither verifies signed-in deployment authorization. Complete [G-QA-08](../go-to-market/GTM_BACKLOG.md) in an approved preview environment using an authorized Free participant and a granted synthetic snapshot. Record the build, both preview flag configurations, the assessed snapshot reference and the result of the diagram download. Check the evidence-row IDs against the same snapshot, and confirm the report does not claim observed reachability. Credentials and grant identifiers stay in the restricted handoff, not this document.
