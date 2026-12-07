> **Scope:** Repeatable technical-evaluator demo for `GET /v1/artifacts/runs/{runId}/export/verify` (TB-307 / ADR 0040 / **TB-886**). Read-only. Does not change the verifier or the export hash format.
>
> **Audience:** Sales engineers and founders walking a principal architect or security reviewer through a committed review. Not a buyer self-serve help topic.

# Verify a committed review export

**Buyer outcome:** The evaluator sees ArchLucid recompute the golden manifest hash and compare it to the commit-time `ManifestGenerated` audit anchor.

**Talk track:** *"This recomputes the manifest hash and checks it against the hash recorded in the audit log when the review was committed. `Match` means those two hashes agree. This is application-layer hash lineage (ADR 0040). It is not write-once storage, not a platform WORM guarantee, and not a PKI signature on the ZIP. The customer applies immutability to exported copies if they need that retention. After the tenant is purged, this live call no longer works unless you kept the receipt."*

**Grounding rule:** `Match` attests commit-time hash lineage for this tenant while the run and audit anchor still exist. It does not certify the architecture, the ZIP bytes, or storage immutability. Offline file checksums live in `export-manifest.json` inside the export ZIP. See [`EVIDENCE_IMMUTABILITY.md`](../library/EVIDENCE_IMMUTABILITY.md) and [`OFFLINE_VERIFIABLE_EXPORT_PORTABILITY.md`](../library/OFFLINE_VERIFIABLE_EXPORT_PORTABILITY.md).

Use a committed sample review in a demo or staging workspace. The walkthrough does not change the review or repair an attestation.

## Request

`ReadAuthority` on the run's tenant. Both routes call the same handler. `200` returns a verdict. `NotAttested` is still `200`.

```http
GET /v1/artifacts/runs/{runId}/export/verify
Authorization: Bearer {token}
Accept: application/json
```

Alias: `GET /v1/artifacts/reviews/{runId}/export/verify`.

Response fields are `RunExportLineageVerificationResponse`: `status`, `runId`, `manifestId`, `committedManifestHash`, `recomputedManifestHash`, `detail`. `status` is `Match`, `Mismatch`, or `NotAttested`. `committedManifestHash` is the `ManifestGenerated` audit anchor when that anchor exists. Each call writes a `RunExportLineageVerified` audit row (run id, status, hashes only).

## Run the demo

You need Bash, curl, jq, the HTTPS **API origin** for your demo environment, the committed review's run ID, and a short-lived bearer token with permission to read that review and download its export. Get the token through your organization's normal sign-in flow. Do not use a customer run or paste the token into a shared terminal, recording, or support ticket.

Run the following in a private terminal. It prompts for the API origin, GUID, and token. The token is not displayed or written into the output files. The script downloads a ZIP only after the lineage check returns `Match` with matching hashes.

```bash
(
  set -euo pipefail
  umask 077
  read -r -p 'HTTPS API origin (no path): ' api
  api=${api%/}
  [[ $api =~ ^https://[A-Za-z0-9.-]+(:[0-9]{1,5})?$ ]] ||
    { echo 'Enter the HTTPS API origin only.' >&2; exit 2; }
  read -r -p 'Committed review run ID: ' run
  [[ $run =~ ^[0-9A-Fa-f]{8}(-[0-9A-Fa-f]{4}){3}-[0-9A-Fa-f]{12}$ ]] ||
    { echo 'Enter the run ID as a GUID.' >&2; exit 2; }
  read -rs -p 'Demo API bearer token: ' token
  printf '\n'
  [[ $token =~ ^[A-Za-z0-9._~+/-]+=*$ ]] ||
    { echo 'Enter the bearer token without the Bearer prefix.' >&2; exit 2; }

  get() {
    local code
    code=$(printf 'header = "Authorization: Bearer %s"\n' "$token" |
      curl --disable --config - --proto '=https' --silent --show-error --fail \
        --connect-timeout 10 --max-time 90 --write-out '%{http_code}' "$@") || return
    [[ $code == 200 ]] || { printf 'Expected HTTP 200, got %s.\n' "$code" >&2; return 1; }
  }

  output=$(mktemp -d "${TMPDIR:-/tmp}/archlucid-export-verify.XXXXXX")
  printf 'Evidence directory: %s\n' "$output"
  endpoint="$api/v1/artifacts/runs/$run/export"
  get --header 'Accept: application/json' --output "$output/verification.json" "$endpoint/verify"

  status=$(jq -er --arg run "$run" '
    select((.runId | ascii_downcase) == ($run | ascii_downcase))
    | .status | select(. == "Match" or . == "Mismatch" or . == "NotAttested")
  ' "$output/verification.json")
  jq '{status, runId, manifestId, committedManifestHash, recomputedManifestHash, detail}' \
    "$output/verification.json"
  case "$status" in
    Match)
      jq -e '
        (.committedManifestHash // "") as $committed
        | (.recomputedManifestHash // "") as $recomputed
        | ($committed | length > 0) and
          (($committed | ascii_downcase) == ($recomputed | ascii_downcase))
      ' "$output/verification.json" >/dev/null
      get --header 'Accept: application/zip' --output "$output/review.zip.part" "$endpoint"
      mv -- "$output/review.zip.part" "$output/review.zip"
      printf 'Export downloaded: %s/review.zip\n' "$output"
      ;;
    Mismatch|NotAttested)
      printf '%s: no export downloaded. Keep the receipt and review with your workspace administrator.\n' "$status" >&2
      exit 1
      ;;
  esac
)
```

## Read the result

This is an **illustrative response**, not a capture from a live tenant. The IDs and hashes are sample values.

`Match` — recomputed hash equals the commit-time audit anchor. `detail` is null.

```json
{
  "status": "Match",
  "runId": "11111111-1111-4111-8111-111111111111",
  "manifestId": "22222222-2222-4222-8222-222222222222",
  "committedManifestHash": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "recomputedManifestHash": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "detail": null
}
```

`Mismatch` — an anchor or sealed hash is present and differs. Verifier detail: `ManifestGenerated audit anchor does not match recomputed manifest hash.` Do not present the export as verified.

```json
{
  "status": "Mismatch",
  "runId": "11111111-1111-4111-8111-111111111111",
  "manifestId": "22222222-2222-4222-8222-222222222222",
  "committedManifestHash": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "recomputedManifestHash": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "detail": "ManifestGenerated audit anchor does not match recomputed manifest hash."
}
```

`NotAttested` — the service cannot attest lineage. This is not proof the export was altered. One shipped detail is `No ManifestGenerated audit anchor found for this run.` Others: `Run has no committed golden manifest.` and `Sealed manifest hash is missing on the committed golden manifest.`

```json
{
  "status": "NotAttested",
  "runId": "11111111-1111-4111-8111-111111111111",
  "manifestId": "22222222-2222-4222-8222-222222222222",
  "committedManifestHash": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "recomputedManifestHash": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "detail": "No ManifestGenerated audit anchor found for this run."
}
```

| Result | Meaning |
| --- | --- |
| `Match` | The recomputed manifest hash agrees with the commit-time audit anchor for this run. |
| `Mismatch` | The hashes disagree, or the recorded lineage is internally inconsistent. Don't present the export as verified. |
| `NotAttested` | The service lacks the evidence needed to attest lineage. This is not proof that the export was altered. |
| HTTP error | No lineage verdict was returned. Check authentication and access for 401 or 403, the run and scope for 404, and whether the review has a sealed manifest for 409. |

The verifier checks **application-layer audit lineage**. It does not inspect every byte of the ZIP you downloaded, digitally sign the file, or prove that storage is write-once or immutable. For a separate file-integrity check, compare the extracted files against the per-file SHA-256 digests in the ZIP's `export-manifest.json`. Keep the verification receipt with the ZIP if you need a record of what the service returned.
