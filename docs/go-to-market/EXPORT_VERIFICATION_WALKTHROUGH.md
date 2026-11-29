# Verify a committed review export

Use a committed sample review in a demo or staging workspace. The walkthrough checks whether ArchLucid can recompute that review's golden manifest hash and match it to the commit-time audit record. It does not change the review or repair an attestation.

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

| Result | Meaning |
| --- | --- |
| `Match` | The recomputed manifest hash agrees with the commit-time audit anchor for this run. |
| `Mismatch` | The hashes disagree, or the recorded lineage is internally inconsistent. Don't present the export as verified. |
| `NotAttested` | The service lacks the evidence needed to attest lineage. This is not proof that the export was altered. |
| HTTP error | No lineage verdict was returned. Check authentication and access for 401 or 403, the run and scope for 404, and whether the review has a sealed manifest for 409. |

The verifier checks **application-layer audit lineage**. It does not inspect every byte of the ZIP you downloaded, digitally sign the file, or prove that storage is write-once or immutable. For a separate file-integrity check, compare the extracted files against the per-file SHA-256 digests in the ZIP's `export-manifest.json`. Keep the verification receipt with the ZIP if you need a record of what the service returned.
