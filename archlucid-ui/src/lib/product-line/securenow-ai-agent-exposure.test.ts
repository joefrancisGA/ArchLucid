import { describe, expect, it } from "vitest";

import {
  isSecureNowAiAgentExposureFinding,
  isSecureNowAiDeclaredInfluenceExposureFinding,
  isSecureNowAiRetrievalStoreWriteExposureFinding,
  SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_METADATA_KEY,
  operationalFindingMetadataFlag,
  SECURENOW_AI_AGENT_EXPOSURE_METADATA_KEY,
  SECURENOW_AI_RETRIEVAL_STORE_WRITE_EXPOSURE_METADATA_KEY,
} from "@/lib/product-line/securenow-ai-agent-exposure";

describe("securenow-ai-agent-exposure", () => {
  it("reads aiAgentExposure metadata flag", () => {
    expect(
      operationalFindingMetadataFlag(
        [{ metadataKey: SECURENOW_AI_AGENT_EXPOSURE_METADATA_KEY, metadataValue: "true" }],
        SECURENOW_AI_AGENT_EXPOSURE_METADATA_KEY,
      ),
    ).toBe(true);

    expect(
      operationalFindingMetadataFlag(
        [{ metadataKey: SECURENOW_AI_AGENT_EXPOSURE_METADATA_KEY, metadataValue: "false" }],
        SECURENOW_AI_AGENT_EXPOSURE_METADATA_KEY,
      ),
    ).toBe(false);
  });

  it("detects AI exposure from title prefix when metadata is absent", () => {
    expect(
      isSecureNowAiAgentExposureFinding({
        title: "AI agent exposure: Privilege path: Role allows read",
        metadata: [],
      }),
    ).toBe(true);
  });

  it("detects declared influence exposure from title prefix", () => {
    expect(
      isSecureNowAiDeclaredInfluenceExposureFinding({
        title: "Declared influence exposure: Privilege path",
        metadata: [],
      }),
    ).toBe(true);
    expect(
      isSecureNowAiDeclaredInfluenceExposureFinding({
        title: "Other finding",
        metadata: [
          {
            metadataKey: SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_METADATA_KEY,
            metadataValue: "true",
          },
        ],
      }),
    ).toBe(true);
  });

  it("detects retrieval write exposure metadata", () => {
    expect(
      isSecureNowAiRetrievalStoreWriteExposureFinding([
        {
          metadataKey: SECURENOW_AI_RETRIEVAL_STORE_WRITE_EXPOSURE_METADATA_KEY,
          metadataValue: "true",
        },
      ]),
    ).toBe(true);
  });
});