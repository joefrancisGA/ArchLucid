import { tryParseJsonResponseText } from "@/lib/parse-json-response-text";

import { throwApiRequestError, type ApiRequestErrorPresentationOptions } from "./http-verbs-get";

/** Parses a 2xx JSON body, or throws ApiRequestError (with correlation) when the body is not JSON. */
export function parseOkJsonResponseOrThrow<T>(
  response: Response,
  text: string,
  correlationId: string,
  options?: ApiRequestErrorPresentationOptions,
): T {
  const parsed = tryParseJsonResponseText<T>(text);

  if (parsed === null) {
    throwApiRequestError(response, text, correlationId, options);
  }

  return parsed;
}