import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ComplianceDriftChartPdfExport } from "./ComplianceDriftChartPdfExport";

const { capture, addImage, save } = vi.hoisted(() => ({
  capture: vi.fn(),
  addImage: vi.fn(),
  save: vi.fn(),
}));

vi.mock("html2canvas", () => ({ default: capture }));
vi.mock("jspdf", () => ({
  jsPDF: class {
    internal = { pageSize: { getWidth: () => 297, getHeight: () => 210 } };
    addImage = addImage;
    save = save;
  },
}));

const points = [{ bucketUtc: "2026-11-01T00:00:00Z", changeCount: 3, changesByType: {} }];
const png = "data:image/png;base64,captured-chart";

function mockCanvas(width: number, height: number) {
  capture.mockResolvedValue({ width, height, toDataURL: () => png });
}

function renderExport() {
  render(<ComplianceDriftChartPdfExport points={points} />);
  return screen.getByRole("button", { name: "Export drift chart as PDF" });
}

describe("ComplianceDriftChartPdfExport", () => {
  beforeEach(() => {
    capture.mockReset();
    addImage.mockClear();
    save.mockClear();
  });

  it.each([
    { width: 200, height: 400 },
    { width: 600, height: 200 },
  ])("fits a $width × $height capture without distorting or clipping the image", async ({ width, height }) => {
    mockCanvas(width, height);
    fireEvent.click(renderExport());

    await waitFor(() => expect(save).toHaveBeenCalledWith("compliance-drift-chart.pdf"));
    expect(addImage).toHaveBeenCalledTimes(1);
    const [image, format, x, y, imageWidth, imageHeight] = addImage.mock.calls[0]!;
    expect(image).toBe(png);
    expect(format).toBe("PNG");
    expect(imageWidth / imageHeight).toBeCloseTo(width / height, 10);
    expect(x).toBeGreaterThanOrEqual(10);
    expect(y).toBeGreaterThanOrEqual(10);
    expect(x + imageWidth).toBeLessThanOrEqual(287);
    expect(y + imageHeight).toBeLessThanOrEqual(200);
    expect(Math.max(imageWidth / 277, imageHeight / 190)).toBeCloseTo(1, 10);
  });

  it("names a failed export and allows the same button to retry", async () => {
    capture.mockRejectedValueOnce(new Error("Cannot capture the chart"));
    mockCanvas(600, 200);
    const button = renderExport();

    fireEvent.click(button);
    expect(await screen.findByRole("alert")).toHaveTextContent(/could not export.*try again/i);
    expect(button).toBeEnabled();
    expect(save).not.toHaveBeenCalled();

    fireEvent.click(button);
    await waitFor(() => expect(save).toHaveBeenCalledTimes(1));
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });
});
