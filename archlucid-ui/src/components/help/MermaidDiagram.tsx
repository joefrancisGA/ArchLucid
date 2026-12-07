"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { useEffect, useId, useLayoutEffect, useMemo, useRef, useState, type RefObject } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback } from "react";

import { HelpMarkdownCodeBlock } from "@/components/help/HelpMarkdownCodeBlock";
import {
  HELP_MERMAID_DIAGRAM_SOURCE_KEY_PARAM,
  helpMermaidDiagramSourceDisclosureHrefFromSearch,
  parseHelpMermaidDiagramSourceKeyMatchesSearch,
} from "@/lib/help/help-mermaid-diagram-source-disclosure-url";
import {
  fitMermaidSvgElementToHost,
  prepareMermaidSvgForResponsiveLayout,
  sanitizeMermaidRenderId,
} from "@/lib/help/help-mermaid";
import { renderMermaidSvgMarkup } from "@/lib/mermaid/mermaid-safe-render";

export type MermaidDiagramProps = {
  readonly source: string;
  readonly accessibleName: string;
  readonly description?: string;
  readonly themeVariables?: Readonly<Record<string, string>>;
};

function useDocumentDarkMode(): boolean {
  const [dark, setDark] = useState(false);

  useEffect(() => {
    const readDark = (): void => {
      setDark(document.documentElement.classList.contains("dark"));
    };

    readDark();

    const observer = new MutationObserver(readDark);
    observer.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ["class"],
    });

    return (): void => {
      observer.disconnect();
    };
  }, []);

  return dark;
}

/** True once the diagram frame has been on-screen (avoids collapsed Mermaid layout inside closed details). */
function useHasBeenVisible(targetRef: RefObject<HTMLElement | null>): boolean {
  const [hasBeenVisible, setHasBeenVisible] = useState(false);

  useEffect(() => {
    if (hasBeenVisible) {
      return;
    }

    const node = targetRef.current;

    if (node === null) {
      return;
    }

    if (typeof IntersectionObserver === "undefined") {
      setHasBeenVisible(true);

      return;
    }

    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          setHasBeenVisible(true);
        }
      },
      { threshold: 0 },
    );

    observer.observe(node);

    return (): void => {
      observer.disconnect();
    };
  }, [hasBeenVisible, targetRef]);

  return hasBeenVisible;
}

/** Client-rendered Mermaid diagram for trusted in-app help markdown. */
export function MermaidDiagram(props: MermaidDiagramProps): React.JSX.Element {
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const reactId = useId();
  const renderId = useMemo(() => sanitizeMermaidRenderId(`help-mermaid-${reactId}`), [reactId]);
  const diagramSourceKey = renderId;
  const helpMermaidDiagramSourceParam = searchParams.get(HELP_MERMAID_DIAGRAM_SOURCE_KEY_PARAM);
  const [helpMermaidDiagramSourceOpen, setHelpMermaidDiagramSourceOpenState] = useState(() =>
    parseHelpMermaidDiagramSourceKeyMatchesSearch(helpMermaidDiagramSourceParam, diagramSourceKey),
  );
  const syncHelpMermaidDiagramSourceOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        helpMermaidDiagramSourceDisclosureHrefFromSearch(searchParams.toString(), open, pathname, diagramSourceKey),
        { scroll: false },
      );
    },
    [diagramSourceKey, pathname, router, searchParams],
  );
  const setHelpMermaidDiagramSourceOpen = useCallback(
    (open: boolean) => {
      setHelpMermaidDiagramSourceOpenState(open);
      syncHelpMermaidDiagramSourceOpenToUrl(open);
    },
    [syncHelpMermaidDiagramSourceOpenToUrl],
  );
  const { source, accessibleName, description, themeVariables } = props;
  const frameRef = useRef<HTMLDivElement>(null);
  const hostRef = useRef<HTMLDivElement>(null);
  const hasBeenVisible = useHasBeenVisible(frameRef);
  const dark = useDocumentDarkMode();
  const [svgMarkup, setSvgMarkup] = useState<string | null>(null);
  const [renderError, setRenderError] = useState<string | null>(null);

  useEffect(() => {
    setHelpMermaidDiagramSourceOpenState(
      parseHelpMermaidDiagramSourceKeyMatchesSearch(helpMermaidDiagramSourceParam, diagramSourceKey),
    );
  }, [diagramSourceKey, helpMermaidDiagramSourceParam]);

  useEffect(() => {
    if (!hasBeenVisible) {
      return;
    }

    let canceled = false;

    async function renderDiagram(): Promise<void> {
      setRenderError(null);
      setSvgMarkup(null);

      try {
        const svg = await renderMermaidSvgMarkup(source, {
          renderIdBase: renderId,
          initialize: (mermaid) => {
            mermaid.initialize({
              startOnLoad: false,
              theme: dark ? "dark" : "neutral",
              securityLevel: "strict",
              fontFamily: "ui-sans-serif, system-ui, sans-serif",
              ...(themeVariables !== undefined ? { themeVariables: { ...themeVariables } } : {}),
            });
          },
        });

        if (!canceled) {
          setSvgMarkup(prepareMermaidSvgForResponsiveLayout(svg));
        }
      }
      catch (error) {
        if (!canceled) {
          const message = error instanceof Error ? error.message : "Diagram could not be rendered.";
          setRenderError(message);
        }
      }
    }

    void renderDiagram();

    return (): void => {
      canceled = true;
    };
  }, [source, dark, renderId, hasBeenVisible, themeVariables]);

  useLayoutEffect(() => {
    if (svgMarkup === null) {
      return;
    }

    const host = hostRef.current;
    const svg = host?.querySelector("svg");

    if (host === null || host === undefined || svg === null || !(svg instanceof SVGSVGElement)) {
      return;
    }

    const applyFit = (): void => {
      const width = host.clientWidth;

      if (width <= 0) {
        return;
      }

      fitMermaidSvgElementToHost(svg, width);
    };

    applyFit();

    // Mermaid layout can settle one frame after insert; re-fit once more.
    const rafId = window.requestAnimationFrame(applyFit);

    const resizeObserver =
      typeof ResizeObserver === "undefined"
        ? null
        : new ResizeObserver(() => {
            applyFit();
          });

    resizeObserver?.observe(host);

    return (): void => {
      window.cancelAnimationFrame(rafId);
      resizeObserver?.disconnect();
    };
  }, [svgMarkup]);

  const descriptionId = description !== undefined ? `${renderId}-description` : undefined;

  return (
    <figure className="relative my-4 w-full min-w-0" role="img" aria-label={accessibleName} aria-describedby={descriptionId}>
      <div
        ref={frameRef}
        className={cn(
          "w-full min-w-0 overflow-x-auto rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-700 dark:bg-neutral-950/80",
        )}
        data-testid="mermaid-diagram-frame"
      >
        {renderError !== null ? (
          <p className={cn("m-0 text-amber-800 dark:text-amber-200", OPERATOR_TYPOGRAPHY.body)} role="alert">
            {renderError}
          </p>
        ) : svgMarkup === null ? (
          <p className={cn("m-0 text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)} aria-live="polite">
            Rendering diagram…
          </p>
        ) : (
          <div
            ref={hostRef}
            className="w-full min-w-0 [&_svg]:block"
            // Mermaid SVG is generated from trusted repo markdown in help topics.
            dangerouslySetInnerHTML={{ __html: svgMarkup }}
            aria-hidden="true"
            data-testid="mermaid-diagram-svg-host"
          />
        )}
      </div>
      {description !== undefined ? (
        <figcaption id={descriptionId} className={cn("mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          {description}
        </figcaption>
      ) : null}
      <details
        className="mt-2"
        open={helpMermaidDiagramSourceOpen}
        onToggle={(event) => setHelpMermaidDiagramSourceOpen(event.currentTarget.open)}
      >
        <summary className={cn("cursor-pointer font-medium text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
          View diagram source
        </summary>
        <HelpMarkdownCodeBlock code={source} language="mermaid" />
      </details>
    </figure>
  );
}
