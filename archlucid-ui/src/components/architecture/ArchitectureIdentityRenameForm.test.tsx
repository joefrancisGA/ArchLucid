import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ArchitectureIdentityRenameForm } from "@/components/architecture/ArchitectureIdentityRenameForm";

const patchArchitectureIdentityMock = vi.fn();

vi.mock("@/lib/api/architecture-identity-api", () => ({
  patchArchitectureIdentity: (...args: unknown[]) => patchArchitectureIdentityMock(...args),
}));

function renderWithQuery(ui: React.JSX.Element): ReturnType<typeof render> {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  return render(<QueryClientProvider client={queryClient}>{ui}</QueryClientProvider>);
}

describe("ArchitectureIdentityRenameForm (CA-31 Working fixture)", () => {
  it("disables save until the name is non-empty and changed", () => {
    renderWithQuery(
      <ArchitectureIdentityRenameForm architectureId="architecture-identity-001" displayName="Payments platform" />,
    );

    const saveButton = screen.getByTestId("architecture-identity-rename-save");
    expect(saveButton).toBeDisabled();

    fireEvent.change(screen.getByTestId("architecture-identity-rename-input"), {
      target: { value: "Retail payments" },
    });

    expect(saveButton).toBeEnabled();
  });

  it("does not submit when the trimmed name is empty", () => {
    renderWithQuery(
      <ArchitectureIdentityRenameForm architectureId="architecture-identity-001" displayName="Payments platform" />,
    );

    fireEvent.change(screen.getByTestId("architecture-identity-rename-input"), {
      target: { value: "   " },
    });

    const saveButton = screen.getByTestId("architecture-identity-rename-save");
    expect(saveButton).toBeDisabled();

    fireEvent.click(saveButton);

    expect(patchArchitectureIdentityMock).not.toHaveBeenCalled();
    expect(screen.getByTestId("architecture-identity-rename-field-error")).toHaveTextContent(/name/i);
  });

  it("explains why Save is disabled after the name is cleared and recovers on a valid edit", () => {
    renderWithQuery(
      <ArchitectureIdentityRenameForm architectureId="architecture-identity-001" displayName="Payments platform" />,
    );

    const name = screen.getByTestId("architecture-identity-rename-input");
    const save = screen.getByTestId("architecture-identity-rename-save");
    const errorId = "architecture-identity-rename-field-error";
    expect(name).toHaveAttribute("aria-invalid", "false");
    expect(screen.queryByTestId(errorId)).not.toBeInTheDocument();

    fireEvent.change(name, { target: { value: "   " } });

    expect(save).toBeDisabled();
    expect(name).toHaveAttribute("aria-invalid", "true");
    expect(name).toHaveAttribute("aria-describedby", errorId);
    expect(screen.getByTestId(errorId)).toHaveTextContent(/name/i);

    fireEvent.change(name, { target: { value: "Retail payments" } });

    expect(save).toBeEnabled();
    expect(name).toHaveAttribute("aria-invalid", "false");
    expect(name).not.toHaveAttribute("aria-describedby");
    expect(screen.queryByTestId(errorId)).not.toBeInTheDocument();
  });

  it("submits a trimmed rename and calls onRenamed", async () => {
    patchArchitectureIdentityMock.mockResolvedValue({
      architectureId: "architecture-identity-001",
      displayName: "Retail payments",
    });

    const onRenamed = vi.fn();

    renderWithQuery(
      <ArchitectureIdentityRenameForm
        architectureId="architecture-identity-001"
        displayName="Payments platform"
        onRenamed={onRenamed}
      />,
    );

    fireEvent.change(screen.getByTestId("architecture-identity-rename-input"), {
      target: { value: "  Retail payments  " },
    });
    fireEvent.click(screen.getByTestId("architecture-identity-rename-save"));

    await vi.waitFor(() => {
      expect(patchArchitectureIdentityMock).toHaveBeenCalledWith("architecture-identity-001", {
        displayName: "Retail payments",
      });
    });

    expect(onRenamed).toHaveBeenCalledWith("Retail payments");
  });
});
