import { act, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { TurnstileBotChallenge } from "@/components/auth/TurnstileBotChallenge";

type CapturedTurnstileOptions = {
  readonly "expired-callback"?: () => void;
  readonly "error-callback"?: () => void;
};

vi.mock("@/lib/auth/turnstile-config", () => ({
  readTurnstileSiteKey: vi.fn(() => "site-key-test"),
}));

describe("TurnstileBotChallenge", () => {
  let capturedOptions: CapturedTurnstileOptions | undefined;

  beforeEach(() => {
    capturedOptions = undefined;
    window.turnstile = {
      render: vi.fn((_container, options) => {
        capturedOptions = options;

        return "widget-test";
      }),
      remove: vi.fn(),
    };
  });

  afterEach(() => {
    delete window.turnstile;
    document.getElementById("archlucid-turnstile-script")?.remove();
  });

  it("announces expired and error callbacks with role=alert", () => {
    const onTokenChange = vi.fn();

    render(<TurnstileBotChallenge onTokenChange={onTokenChange} />);

    expect(capturedOptions).toBeDefined();

    act(() => {
      capturedOptions?.["expired-callback"]?.();
    });

    expect(screen.getByRole("alert")).toHaveTextContent(/expired/i);
    expect(onTokenChange).toHaveBeenCalledWith(null);

    act(() => {
      capturedOptions?.["error-callback"]?.();
    });

    expect(screen.getByRole("alert")).toHaveTextContent(/could not load/i);
  });
});