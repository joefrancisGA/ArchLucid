import type { Page } from "@playwright/test";

export type OwnerShapeCompactMetrics = {
  nodeCount: number;
  visibleNodeCount: number;
  minNodeHeight: number;
  viewBoxToUnionWidthRatio: number;
  viewBoxToUnionHeightRatio: number;
  zoomPercent: number;
  cameraScrollWidth: number;
  cameraClientWidth: number;
  outlineEdgeRows: number;
  outlineNodesPanelVisible: boolean;
  honeyNodeFillCount: number;
  peeringPairCount: number;
  peeringPairs: Array<{ distance: number; threshold: number }>;
  containsAlpack: boolean;
};

export async function readOwnerShapeCompactMetrics(
  page: Page,
  minNodeHeightPx: number,
): Promise<OwnerShapeCompactMetrics | null> {
  return page.evaluate((minHeight) => {
    const viewport = document.querySelector('[data-testid="architecture-diagram-viewport"]');
    const camera = document.querySelector('[data-testid="architecture-diagram-camera"]');
    const svg = document.querySelector('[data-testid="architecture-diagram-svg-host"] svg');

    if (viewport === null || camera === null || !(svg instanceof SVGSVGElement)) {
      return null;
    }

    const mapLocalBBox = (element: SVGGraphicsElement): { x: number; y: number; w: number; h: number } | null => {
      const local = element.getBBox();
      const elementScreenCtm = element.getScreenCTM();
      const svgScreenCtm = svg.getScreenCTM();

      if (elementScreenCtm === null || svgScreenCtm === null) {
        return null;
      }

      let toSvg: DOMMatrix;
      try {
        toSvg = svgScreenCtm.inverse().multiply(elementScreenCtm);
      } catch {
        // `inverse()` can throw if the matrix is non-invertible or during transient render states.
        // Returning null keeps the helper robust inside `page.evaluate`.
        return null;
      }

      const corners: Array<readonly [number, number]> = [
        [local.x, local.y],
        [local.x + local.width, local.y],
        [local.x, local.y + local.height],
        [local.x + local.width, local.y + local.height],
      ];
      let minX = Number.POSITIVE_INFINITY;
      let minY = Number.POSITIVE_INFINITY;
      let maxX = Number.NEGATIVE_INFINITY;
      let maxY = Number.NEGATIVE_INFINITY;

      for (const [x, y] of corners) {
        const point = svg.createSVGPoint();
        point.x = x;
        point.y = y;
        const mapped = point.matrixTransform(toSvg);
        minX = Math.min(minX, mapped.x);
        minY = Math.min(minY, mapped.y);
        maxX = Math.max(maxX, mapped.x);
        maxY = Math.max(maxY, mapped.y);
      }

      if (!Number.isFinite(minX) || maxX <= minX || maxY <= minY) {
        return null;
      }

      return { x: minX, y: minY, w: maxX - minX, h: maxY - minY };
    };

    const viewportRect = viewport.getBoundingClientRect();
    const nodeElements = [...svg.querySelectorAll("g.node")];
    const nodeRects = nodeElements.map((node) => {
      const rect = node.getBoundingClientRect();

      return { x: rect.x, y: rect.y, w: rect.width, h: rect.height };
    });
    const visibleNodeCount = nodeRects.filter((node) => {
      const intersectionW = Math.max(
        0,
        Math.min(node.x + node.w, viewportRect.right) - Math.max(node.x, viewportRect.left),
      );
      const intersectionH = Math.max(
        0,
        Math.min(node.y + node.h, viewportRect.bottom) - Math.max(node.y, viewportRect.top),
      );
      const intersectionArea = intersectionW * intersectionH;
      const nodeArea = node.w * node.h;

      return nodeArea > 0 && intersectionArea / nodeArea >= 0.5;
    }).length;

    const mappedBoxes = nodeElements.flatMap((node) => {
      if (!(node instanceof SVGGraphicsElement)) {
        return [];
      }

      const mapped = mapLocalBBox(node);

      return mapped === null ? [] : [mapped];
    });
    const union = mappedBoxes.reduce(
      (acc, box) => ({
        minX: Math.min(acc.minX, box.x),
        minY: Math.min(acc.minY, box.y),
        maxX: Math.max(acc.maxX, box.x + box.w),
        maxY: Math.max(acc.maxY, box.y + box.h),
      }),
      {
        minX: Number.POSITIVE_INFINITY,
        minY: Number.POSITIVE_INFINITY,
        maxX: Number.NEGATIVE_INFINITY,
        maxY: Number.NEGATIVE_INFINITY,
      },
    );
    const mappedUnionWidth = union.maxX - union.minX;
    const mappedUnionHeight = union.maxY - union.minY;
    const viewBoxParts = (svg.getAttribute("viewBox") ?? "0 0 0 0").trim().split(/[\s,]+/u).map(Number.parseFloat);
    const viewBoxWidth = viewBoxParts[2] ?? 0;
    const viewBoxHeight = viewBoxParts[3] ?? 0;

    const peeringPairs: Array<{ distance: number; threshold: number }> = [];
    const rowTolerance = Math.max(8, (nodeRects[0]?.h ?? 0) * 0.35);
    const sortedByRow = [...nodeRects].sort((left, right) => left.y - right.y || left.x - right.x);
    const firstRow = sortedByRow.filter((node) => Math.abs(node.y - (sortedByRow[0]?.y ?? 0)) <= rowTolerance);
    firstRow.sort((left, right) => left.x - right.x);

    for (let index = 1; index < firstRow.length; index += 1) {
      const left = firstRow[index - 1]!;
      const right = firstRow[index]!;
      const distance = Math.hypot(
        left.x + left.w / 2 - (right.x + right.w / 2),
        left.y + left.h / 2 - (right.y + right.h / 2),
      );
      const threshold = 2 * Math.max(left.w, right.w);
      peeringPairs.push({ distance, threshold });
    }

    const zoomPercent = Number.parseInt(
      (document.querySelector('[data-testid="architecture-diagram-zoom-input"]') as HTMLInputElement | null)?.value
        ?? "100",
      10,
    );

    // Guard against empty/invalid unions (e.g., when all mapped boxes are null and the union reduce keeps ±Infinity).
    const safeMappedUnionWidth = Number.isFinite(mappedUnionWidth) ? mappedUnionWidth : 0;
    const safeMappedUnionHeight = Number.isFinite(mappedUnionHeight) ? mappedUnionHeight : 0;

    const viewBoxToUnionWidthRatio = safeMappedUnionWidth > 0 ? viewBoxWidth / safeMappedUnionWidth : Number.NaN;
    const viewBoxToUnionHeightRatio = safeMappedUnionHeight > 0 ? viewBoxHeight / safeMappedUnionHeight : Number.NaN;

    return {
      nodeCount: nodeElements.length,
      visibleNodeCount,
      minNodeHeight: nodeRects.reduce((acc, node) => Math.min(acc, node.h), Number.POSITIVE_INFINITY),
      viewBoxToUnionWidthRatio,
      viewBoxToUnionHeightRatio,
      zoomPercent,
      cameraScrollWidth: camera.scrollWidth,
      cameraClientWidth: camera.clientWidth,
      outlineEdgeRows:
        document.querySelector('[data-testid="infra-diagrams-outline-edges-panel"] tbody')?.querySelectorAll("tr")
          .length ?? 0,
      outlineNodesPanelVisible:
        document.querySelector('[data-testid="infra-diagrams-outline-nodes-panel"]') !== null,
      honeyNodeFillCount: [...svg.querySelectorAll("g.node rect, g.node .node-card")].filter((rect) => {
        const fill = rect.getAttribute("fill") ?? window.getComputedStyle(rect).fill;

        return fill.toLowerCase() === "#d4a84b" || fill.toLowerCase() === "rgb(212, 168, 75)";
      }).length,
      peeringPairCount: peeringPairs.length,
      peeringPairs,
      containsAlpack: svg.outerHTML.includes("alpack"),
    };
  }, minNodeHeightPx);
}