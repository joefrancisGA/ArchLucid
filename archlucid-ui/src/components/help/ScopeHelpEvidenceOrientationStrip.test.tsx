import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { ScopeHelpEvidenceOrientationStrip } from "@/components/help/ScopeHelpEvidenceOrientationStrip";

describe("ScopeHelpEvidenceOrientationStrip", () => {
  it("omits the in-band claim callout when the header strip owns claim discipline", () => {
    const { container } = render(<ScopeHelpEvidenceOrientationStrip />);

    expect(container.firstChild).toBeNull();
  });
});
