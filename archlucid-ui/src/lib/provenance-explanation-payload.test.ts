import { describe, expect, it } from "vitest";

import { parseProvenanceExplanationPayload } from "./provenance-explanation-payload";

describe("parseProvenanceExplanationPayload", () => {
  it("parses coordinator 501 stub and RFC7807-compatible fields", () => {
    expect(
      parseProvenanceExplanationPayload({
        message: "Explanation feature pending",
        detail: "",
        title: "",
      }),
    ).toEqual({
      message: "Explanation feature pending",
      detail: "",
      title: "",
      aggregateExplanationPathTemplate: null,
      granularExplanationPathTemplate: null,
      errorCode: null,
    });

    expect(
      parseProvenanceExplanationPayload({ detail: "x", title: "y" }),
    ).toEqual({
      message: null,
      detail: "x",
      title: "y",
      aggregateExplanationPathTemplate: null,
      granularExplanationPathTemplate: null,
      errorCode: null,
    });
  });

  it("returns nulls for non-objects", () => {
    expect(parseProvenanceExplanationPayload(null)).toEqual({
      message: null,
      detail: null,
      title: null,
      aggregateExplanationPathTemplate: null,
      granularExplanationPathTemplate: null,
      errorCode: null,
    });

    expect(parseProvenanceExplanationPayload("x")).toEqual({
      message: null,
      detail: null,
      title: null,
      aggregateExplanationPathTemplate: null,
      granularExplanationPathTemplate: null,
      errorCode: null,
    });
  });

  it("preserves explanation path templates and error codes from coordinator payloads", () => {
    expect(
      parseProvenanceExplanationPayload({
        detail: "Not ready",
        aggregateExplanationPathTemplate: "/runs/{runId}/explanation",
        granularExplanationPathTemplate: "/nodes/{runId}/detail",
        errorCode: "provenance.explanation.pending",
      }),
    ).toEqual({
      message: null,
      detail: "Not ready",
      title: null,
      aggregateExplanationPathTemplate: "/runs/{runId}/explanation",
      granularExplanationPathTemplate: "/nodes/{runId}/detail",
      errorCode: "provenance.explanation.pending",
    });
  });
});
