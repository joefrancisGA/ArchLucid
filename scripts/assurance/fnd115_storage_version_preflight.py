"""Probe comparable storage configuration versions on one disposable Azure account."""

import argparse
import http.client
import json
import re
import subprocess
import time
from urllib.parse import quote


HOST = "management.azure.com"
ARM_VERSION = "2025-08-01"
GRAPH_VERSION = "2024-04-01"
GRAPH_PATH = f"/providers/Microsoft.ResourceGraph/resources?api-version={GRAPH_VERSION}"
MAX_BYTES = 256 * 1024
MAX_SECONDS = 30
ACCOUNT = re.compile(
    r"/subscriptions/([0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})"
    r"/resourceGroups/[a-z0-9_.()\-]{1,90}"
    r"/providers/Microsoft\.Storage/storageAccounts/[a-z0-9]{3,24}",
    re.IGNORECASE | re.ASCII,
)
# Accept a comparable, strong, opaque HTTP tag only. Never promote a timestamp, hash, or weak tag.
STRONG_ETAG = re.compile(r'"[!#-~]{1,256}"')


class Abstain(Exception):
    """Explain why the preflight cannot proceed without exposing its inputs."""

    def __init__(self, reason, source=None):
        super().__init__(reason)
        self.reason = reason
        self.source = source


def unique_object(pairs):
    result = dict(pairs)
    if len(result) != len(pairs):
        raise ValueError("duplicate JSON key")
    return result


def request_json(method, path, token, payload=None):
    """One bounded HTTPS request to Azure management. Redirects are not followed."""
    conn = http.client.HTTPSConnection(HOST, timeout=8)
    try:
        headers = {"Authorization": "Bearer " + token, "Accept": "application/json"}
        body = None
        if payload is not None:
            headers["Content-Type"] = "application/json"
            body = json.dumps(payload).encode("utf-8")
        conn.request(method, path, body=body, headers=headers)
        with conn.getresponse() as response:
            if response.status != 200:
                raise Abstain(f"http-{response.status}")
            tags = response.headers.get_all("ETag") or []
            raw = response.read(MAX_BYTES + 1)
            if len(raw) > MAX_BYTES:
                raise Abstain("response-too-large")
            return json.loads(raw, object_pairs_hook=unique_object), tags
    except (OSError, http.client.HTTPException):
        raise Abstain("request-failed") from None
    except ValueError:
        raise Abstain("invalid-provider-response") from None
    finally:
        conn.close()


def access_token(subscription):
    try:
        result = subprocess.run(
            ["az", "account", "get-access-token", "--subscription", subscription,
             "--resource", f"https://{HOST}/", "--query", "accessToken", "--output", "tsv",
             "--only-show-errors"],
            capture_output=True, text=True, check=True, timeout=15,
        )
    except FileNotFoundError:
        raise Abstain("azure-cli-unavailable") from None
    except (OSError, subprocess.SubprocessError, UnicodeError):
        raise Abstain("azure-reader-session-unavailable") from None
    token = result.stdout.strip()
    if not re.fullmatch(r"[A-Za-z0-9._~+/=\-]{1,16384}", token):
        raise Abstain("azure-reader-token-unavailable")
    return token


def read_graph(data, resource_id):
    if not isinstance(data, dict):
        raise Abstain("graph-incomplete", "resource-graph")
    truncated = data.get("resultTruncated")
    if (truncated is not False and truncated != "false") or data.get("$skipToken") not in (None, ""):
        raise Abstain("graph-incomplete", "resource-graph")
    if not isinstance(data.get("data"), list) or len(data["data"]) != 1 or any(
        type(data.get(key)) is not int or data[key] != 1 for key in ("count", "totalRecords")
    ):
        raise Abstain("graph-not-exactly-one-row", "resource-graph")
    row = exact_resource(data["data"][0], resource_id, "resource-graph")
    return strong_tag(row.get("etag"), "resource-graph"), explicit_bool(row.get("properties"), "resource-graph")


def read_arm(data, headers, resource_id, source):
    resource = exact_resource(data, resource_id, source)
    tags = list(headers)
    if len(tags) > 1:
        raise Abstain("ambiguous-arm-etag", source)
    if "etag" in resource:
        tags.append(resource["etag"])
    tags = [strong_tag(tag, source) for tag in tags]
    if not tags:
        raise Abstain("strong-etag-unavailable", source)
    if len(set(tags)) != 1:
        raise Abstain("ambiguous-arm-etag", source)
    return tags[0], explicit_bool(resource.get("properties"), source)


def exact_resource(data, resource_id, source):
    observed_id = data.get("id") if isinstance(data, dict) else None
    if not isinstance(observed_id, str) or not ACCOUNT.fullmatch(observed_id) or observed_id.lower() != resource_id.lower():
        raise Abstain("resource-id-mismatch", source)
    return data


def strong_tag(value, source):
    if not isinstance(value, str) or not STRONG_ETAG.fullmatch(value):
        raise Abstain("strong-etag-unavailable", source)
    return value


def explicit_bool(properties, source):
    if not isinstance(properties, dict) or type(properties.get("allowBlobPublicAccess")) is not bool:
        raise Abstain("explicit-property-unavailable", source)
    return properties["allowBlobPublicAccess"]


def probe(resource_id, request=request_json, token_provider=access_token, clock=time.monotonic):
    match = ACCOUNT.fullmatch(resource_id)
    if match is None:
        raise Abstain("invalid-storage-account-id")
    subscription = match[1]
    token = token_provider(subscription)
    arm_path = quote(resource_id, safe="/") + f"?api-version={ARM_VERSION}"
    graph_payload = {
        "subscriptions": [subscription],
        # Request the literal provider row. An absent storage ETag is an abstention, not a query error
        # caused by projecting a column that is not in Resource Graph's schema.
        "query": f"Resources | where id =~ '{resource_id}'",
        "options": {"$top": 2, "resultFormat": "objectArray", "allowPartialScopes": False},
    }
    started = clock()

    def read(source, method, path, payload=None):
        try:
            result = request(method, path, token, payload)
        except Abstain as err:
            raise Abstain(err.reason, source) from None
        if clock() - started > MAX_SECONDS:
            raise Abstain("collection-window-exceeded", source)
        return result

    before = read_arm(*read("arm-before", "GET", arm_path), resource_id, "arm-before")
    graph, _ = read("resource-graph", "POST", GRAPH_PATH, graph_payload)
    indexed = read_graph(graph, resource_id)
    after = read_arm(*read("arm-after", "GET", arm_path), resource_id, "arm-after")
    if before != after:
        raise Abstain("arm-changed-during-read")
    if indexed[0] != before[0]:
        raise Abstain("etag-mismatch")
    if indexed[1] != before[1]:
        raise Abstain("same-etag-value-disagreement")

    return {"result": "candidate-match", "allowBlobPublicAccess": before[1], "receiptEmitted": False}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--disposable-account-id", required=True, help="Full ARM ID of one disposable storage account")
    args = parser.parse_args(argv)
    try:
        report = probe(args.disposable_account_id)
    except Abstain as err:
        report = {"result": "abstain", "reason": err.reason, "receiptEmitted": False}
        if err.source:
            report["source"] = err.source
    print(json.dumps(report, sort_keys=True))
    return 0 if report["result"] == "candidate-match" else 2


if __name__ == "__main__":
    raise SystemExit(main())
