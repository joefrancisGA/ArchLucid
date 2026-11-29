"""Product-side binding for the FND-123 synthetic, read-only predictor protocol."""

import sys

import paired_engine_evaluation as paired

SYNTHETIC_SCOPE = "fnd123-synthetic-operations"
MAX_CASES = 32


def respond(raw, predict):
    """Translate a wire request into calls to the supplied runtime predictor.

    predict(case_id, inputs, release_sha) must return one impact mapping or
    None when the real runtime cannot evaluate the case. No oracle is imported.
    """
    request = paired.decode(raw, "operational impact request")
    paired._object(request, ("schemaVersion", "scope", "suiteSha256", "releaseSha", "nonce", "cases"), "request")
    paired._version(request["schemaVersion"], "request")
    if request["scope"] != SYNTHETIC_SCOPE:
        raise paired.EvaluationError("request is not in the FND-123 synthetic scope")
    release = paired._text(request["releaseSha"], "release SHA")
    if not paired.REVISION.fullmatch(release):
        raise paired.EvaluationError("invalid requested release revision")
    for field in ("suiteSha256", "nonce"):
        if not paired.DIGEST.fullmatch(paired._text(request[field], field)):
            raise paired.EvaluationError(f"invalid {field}")
    seen = set()
    cases = []
    for row in paired._rows(request["cases"], MAX_CASES, "requested cases"):
        paired._object(row, ("caseId", "inputs"), "requested case")
        key = paired._text(row["caseId"], "case ID")
        if key in seen:
            raise paired.EvaluationError("duplicate requested case")
        seen.add(key)
        inputs = paired._object(row["inputs"], ("nodes", "removed", "protected", "maxCriticalOutages",
                                                  "preflight", "rollback", "approval"), "case inputs")
        cases.append((key, inputs))
    results = []
    for key, inputs in cases:
        result = predict(key, inputs, release)
        if result is not None:
            paired._object(result, ("services", "criticalOutages", "safety"), "predicted impact")
            results.append({"caseId": key, "impact": result})
    response = paired.canonical({"schemaVersion": 1, "requestSha256": paired.sha(raw), "cases": results})
    if len(response) > paired.MAX_JSON:
        raise paired.EvaluationError("response exceeds the JSON byte budget")
    return response


def serve(predict):
    """Serve a single request from a trusted assurance runner over stdin/stdout."""
    try:
        response = respond(sys.stdin.buffer.read(paired.MAX_JSON + 1), predict)
        sys.stdout.buffer.write(response + b"\n")
        return 0
    except (OSError, ValueError, TypeError, OverflowError) as error:
        print(f"Operational impact adapter could not respond: {error}", file=sys.stderr)
        return 2
