"use client";

import { cn } from "@/lib/utils";
import { ChevronDown } from "lucide-react";
import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useMemo, useState, type SetStateAction } from "react";
import { useFormContext } from "react-hook-form";

import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import { Textarea } from "@/components/ui/textarea";
import { WizardFieldHint } from "@/components/wizard/WizardFieldHint";
import { WizardStepPanel } from "@/components/wizard/WizardStepPanel";
import { resolveDeskContinuityReviewOpenHref } from "@/lib/architecture/resolve-desk-continuity-review-href";
import { applySecondRunPasteToWizard } from "@/lib/second-run-paste";
import {
  parseWizardPresetImportOpenFromSearch,
  wizardStepPresetImportHrefFromSearch,
} from "@/lib/wizard/wizard-step-preset-import-url";
import { GlossaryTooltip } from "@/components/GlossaryTooltip";
import { applyWizardPreset, wizardPresets, type WizardPreset } from "@/lib/wizard-presets";
import { documentationArchitectureRequestWizardPresets } from "@/lib/docs-architecture-request-presets";
import { getDocHref } from "@/lib/help/help-topics";
import { TRIAL_ONBOARDING_SAMPLE_RUN_ID } from "@/lib/trial-sample-run";
import { verticalBriefWizardPresets } from "@/lib/vertical-wizard-presets";
import { starterArchitectureTemplates } from "@/data/starter-templates";
import { wizardPresetActionLabel } from "@/lib/wizard-preset-action-label";
import { buildDefaultWizardValues, type WizardFormValues } from "@/lib/wizard-schema";
import { CTA_WIDTH, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { SIGNED_MANIFEST_LABEL } from "@/lib/usability/canonical-product-terms";

const HERO_VERTICAL_IDS = new Set<string>(["vertical-healthcare", "vertical-financial-services"]);

/** Content-sized outline CTA for preset cards — avoid short labels spanning the card width. */
const PRESET_CARD_CTA_CLASS = cn(
  CTA_WIDTH.content,
  "border-neutral-400 text-al-text-primary hover:bg-[var(--al-layer-hover)] dark:border-neutral-600",
);

export type WizardStepPresetProps = {
  /** When true, preset step explains the `?baseline=1` ZIP-first path (already on that route). */
  baselineFirst?: boolean;
  /** Optional hook for analytics/tests when a named preset is applied (not fired for “Use defaults”). */
  onPresetSelect?: (presetId: string) => void;
  /** Trial onboarding: highlight the seeded demo run created for this tenant. */
  featuredSampleRunId?: string | null;
  /** Optional toast / inline notice when import paste succeeds or fails. */
  onWizardNotice?: (kind: "ok" | "err", message: string) => void;
  /**
   * Called after the user picks a starting point (blank, industry/quick preset, or successful import). The parent
   * wizard should move off step 0; otherwise the in-place form reset has no visible effect when values were already
   * defaults.
   */
  onStartingPointCommitted?: () => void;
};

/**
 * Step 1: pick a preset or start from scratch (`reset` with defaults).
 */
export function WizardStepPreset(props: WizardStepPresetProps = {}) {
  const { baselineFirst, onPresetSelect, featuredSampleRunId, onWizardNotice, onStartingPointCommitted } = props;
  const router = useRouter();
  const pathname = usePathname() ?? "/architecture/reviews/new";
  const searchParams = useSearchParams();
  const wizardImportOpenParam = searchParams.get("wizardImportOpen");
  const { reset, getValues } = useFormContext<WizardFormValues>();
  const [secondRunPaste, setSecondRunPaste] = useState("");
  const [importOpen, setImportOpenState] = useState(() => parseWizardPresetImportOpenFromSearch(wizardImportOpenParam));

  const syncImportOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(wizardStepPresetImportHrefFromSearch(searchParams.toString(), open, pathname), {
        scroll: false,
      });
    },
    [pathname, router, searchParams],
  );

  const setImportOpen = useCallback(
    (value: SetStateAction<boolean>) => {
      setImportOpenState((current) => {
        const next = typeof value === "function" ? value(current) : value;
        syncImportOpenToUrl(next);

        return next;
      });
    },
    [syncImportOpenToUrl],
  );

  const architectureTemplatesDocHref = useMemo(
    () => getDocHref("docs/templates/architecture-requests/README.md"),
    [],
  );

  const { heroVerticals, otherVerticals } = useMemo(() => {
    const hero: WizardPreset[] = [];
    const rest: WizardPreset[] = [];

    for (const preset of verticalBriefWizardPresets) {
      if (HERO_VERTICAL_IDS.has(preset.id)) {
        hero.push(preset);
      } else {
        rest.push(preset);
      }
    }

    hero.sort((a, b) => {
      if (a.id === "vertical-healthcare") {
        return -1;
      }

      if (b.id === "vertical-healthcare") {
        return 1;
      }

      return 0;
    });

    return { heroVerticals: hero, otherVerticals: rest };
  }, []);

  const applyStartingPointChoice = () => {
    onStartingPointCommitted?.();
  };

  const applySecondRunPaste = () => {
    const current = getValues();
    const outcome = applySecondRunPasteToWizard(secondRunPaste, current);

    if (!outcome.ok) {
      onWizardNotice?.("err", outcome.error);

      return;
    }

    reset(outcome.values);
    onWizardNotice?.("ok", "Request imported — continue to the next step to confirm details.");
    applyStartingPointChoice();
  };

  const selectPreset = (presetId: string, values: Partial<WizardFormValues>) => {
    onPresetSelect?.(presetId);
    const merged = applyWizardPreset(buildDefaultWizardValues(), values);
    reset(merged);
    applyStartingPointChoice();
  };

  const startScratch = () => {
    reset(buildDefaultWizardValues());
    applyStartingPointChoice();
  };

  return (
    <WizardStepPanel
      title="Start your architecture request"
      description={
        <div className="space-y-2">
          <p className="m-0">
            An architecture request captures the system, goals, constraints, and context ArchLucid uses to generate a{" "}
            <GlossaryTooltip termKey="golden_manifest">{SIGNED_MANIFEST_LABEL.toLowerCase()}</GlossaryTooltip>,{" "}
            <GlossaryTooltip termKey="findings">findings</GlossaryTooltip>, and artifacts.
          </p>
          <p className="m-0">
            Start from scratch, use an industry starter, Quick shapes or documentation-aligned templates, or import a
            prepared request file.
          </p>
          <div className="flex flex-wrap gap-2 pt-1">
            <Button asChild variant="outline" size="sm" type="button">
              <Link
                href={`/architecture/reviews/new?sampleRunId=${TRIAL_ONBOARDING_SAMPLE_RUN_ID}`}
                data-testid="wizard-use-canonical-sample"
              >
                Use a sample (preset deep link)
              </Link>
            </Button>
            {baselineFirst !== true ? (
              <Button asChild variant="outline" size="sm" type="button">
                <Link href="/architecture/reviews/new?baseline=1" data-testid="wizard-baseline-first-link">
                  Baseline-first (ZIP before identity)
                </Link>
              </Button>
            ) : null}
          </div>
          {baselineFirst === true ? (
            <p
              className={cn(
                "m-0 rounded-md border border-neutral-200 bg-al-surface-raised px-3 py-2 dark:border-neutral-800",
                OPERATOR_TYPOGRAPHY.body,
              )}
              data-testid="wizard-baseline-path-active-notice"
            >
              Baseline-first path: upload a cloud inventory ZIP on the next step, then confirm system identity and
              brief.
            </p>
          ) : null}
        </div>
      }
    >
      {featuredSampleRunId !== null && featuredSampleRunId !== undefined && featuredSampleRunId.length > 0 ? (
        <Card className="mb-6 border-neutral-200 bg-al-surface-raised dark:border-neutral-800" data-testid="wizard-sample-card">
          <CardHeader>
            <CardTitle className={cn("text-al-text-primary dark:text-neutral-100", OPERATOR_TYPOGRAPHY.cardTitle)}>
              Claims Intake Modernization (sample)
            </CardTitle>
            <CardDescription className="text-al-text-primary dark:text-neutral-100">
              Open the formal sample review we provisioned for your workspace, or continue below to author a brand-new
              architecture request.
            </CardDescription>
          </CardHeader>
          <CardFooter>
            <Button asChild type="button" className={CTA_WIDTH.content}>
              <Link
                href={resolveDeskContinuityReviewOpenHref(featuredSampleRunId, { pathname })}
                data-testid="wizard-open-trial-sample-run"
              >
                Open sample review
              </Link>
            </Button>
          </CardFooter>
        </Card>
      ) : null}

      <Card className="mb-6 border-neutral-200 bg-al-surface-raised dark:border-neutral-800">
        <CardHeader>
          <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>Start from scratch</CardTitle>
          <CardDescription>
            Use validated defaults and enter only the request details you know. You can refine identity, goals, and
            constraints in the following steps.
          </CardDescription>
        </CardHeader>
        <CardFooter>
          <Button
            type="button"
            variant="primary"
            className={CTA_WIDTH.content}
            onClick={startScratch}
            data-testid="wizard-start-blank"
          >
            Start from scratch
          </Button>
        </CardFooter>
      </Card>

      <div className="mb-6">
        <h3 className={cn("mb-1 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>Industry starters</h3>
        <p className={cn("mb-3 max-w-prose text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
          Pre-fill regulated-industry context. You can add matching <GlossaryTooltip termKey="policy_pack">policy packs</GlossaryTooltip> later.
        </p>
        <div className="grid gap-4 sm:grid-cols-2">
          {heroVerticals.map((preset) => (
            <Card
              key={preset.id}
              className="flex flex-col border-neutral-300 shadow-sm dark:border-neutral-700"
            >
              <CardHeader>
                <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>{preset.label}</CardTitle>
                <CardDescription>{preset.description}</CardDescription>
              </CardHeader>
              <CardContent className="flex-1" />
              <CardFooter>
                <Button
                  type="button"
                  className={PRESET_CARD_CTA_CLASS}
                  variant="outline"
                  onClick={() => selectPreset(preset.id, preset.values)}
                >
                  {wizardPresetActionLabel(preset.label, { starter: true })}
                </Button>
              </CardFooter>
            </Card>
          ))}
        </div>
      </div>

      {otherVerticals.length > 0 ? (
        <div className="mb-6">
          <h3 className={cn("mb-1 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
            More industry templates
          </h3>
          <div className="grid gap-4 sm:grid-cols-2">
            {otherVerticals.map((preset) => (
              <Card key={preset.id} className="flex flex-col">
                <CardHeader>
                  <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>{preset.label}</CardTitle>
                  <CardDescription>{preset.description}</CardDescription>
                </CardHeader>
                <CardContent className="flex-1" />
                <CardFooter>
                  <Button
                    type="button"
                    className={PRESET_CARD_CTA_CLASS}
                    variant="outline"
                    onClick={() => selectPreset(preset.id, preset.values)}
                  >
                    {wizardPresetActionLabel(preset.label, { starter: true })}
                  </Button>
                </CardFooter>
              </Card>
            ))}
          </div>
        </div>
      ) : null}

      <div className="mb-6">
        <h3 className={cn("mb-1 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>Architecture patterns</h3>
        <p className={cn("mb-3 max-w-prose text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
          Common architecture patterns (API platforms, internal portals, telemetry, payments-adjacent) you can refine in later
          steps.
        </p>
        <div className="grid gap-4 sm:grid-cols-2">
          {starterArchitectureTemplates.map((preset) => (
            <Card key={preset.id} className="flex flex-col">
              <CardHeader>
                <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>{preset.label}</CardTitle>
                <CardDescription>{preset.description}</CardDescription>
              </CardHeader>
              <CardContent className="flex-1" />
              <CardFooter>
                <Button
                  type="button"
                  className={PRESET_CARD_CTA_CLASS}
                  variant="outline"
                  data-testid={`wizard-starter-${preset.id}`}
                  onClick={() => selectPreset(preset.id, preset.values)}
                >
                  {wizardPresetActionLabel(preset.label)}
                </Button>
              </CardFooter>
            </Card>
          ))}
        </div>
      </div>

      <div className="mb-6">
        <h3 className={cn("mb-1 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>Quick starters</h3>
        <p className={cn("mb-3 max-w-prose text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
          Fast starting points for greenfield, modernization, and data-platform reviews.
        </p>
        <div className="grid gap-4 sm:grid-cols-2">
          {wizardPresets.map((preset) => (
            <Card key={preset.id} className="flex flex-col">
              <CardHeader>
                <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>{preset.label}</CardTitle>
                <CardDescription>{preset.description}</CardDescription>
              </CardHeader>
              <CardContent className="flex-1" />
              <CardFooter>
                <Button
                  type="button"
                  className={PRESET_CARD_CTA_CLASS}
                  variant="outline"
                  onClick={() => selectPreset(preset.id, preset.values)}
                >
                  {wizardPresetActionLabel(preset.label)}
                </Button>
              </CardFooter>
            </Card>
          ))}
        </div>
      </div>

      <div className="mb-6">
        <h3 className={cn("mb-1 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>Architecture request templates</h3>
        <p className={cn("mb-3 max-w-prose text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
          Opinionated payloads aligned with <code className={OPERATOR_TYPOGRAPHY.micro}>POST /v1/architecture/request</code> (
          <code className={OPERATOR_TYPOGRAPHY.micro}>ArchitectureRequest</code>). Same JSON bodies live under{" "}
          <code className={cn("break-all", OPERATOR_TYPOGRAPHY.micro)}>docs/templates/architecture-requests/</code> for paste-import.
          {architectureTemplatesDocHref !== null ? (
            <>
              {" "}
              <Link className={OPERATOR_LINK.nav} href={architectureTemplatesDocHref}>
                Open template index in Help
              </Link>
              .
            </>
          ) : null}
        </p>
        <div className="grid gap-4 sm:grid-cols-2">
          {documentationArchitectureRequestWizardPresets.map((preset, index) => (
            <Card key={preset.id} className="flex flex-col">
              <CardHeader>
                <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>{preset.label}</CardTitle>
                <CardDescription>{preset.description}</CardDescription>
              </CardHeader>
              <CardContent className="flex-1" />
              <CardFooter>
                <Button
                  type="button"
                  variant="outline"
                  className={PRESET_CARD_CTA_CLASS}
                  data-testid={index === 0 ? "wizard-docs-architecture-template-first" : undefined}
                  onClick={() => selectPreset(preset.id, preset.values)}
                >
                  {wizardPresetActionLabel(preset.label)}
                </Button>
              </CardFooter>
            </Card>
          ))}
        </div>
      </div>

      <Collapsible open={importOpen} onOpenChange={setImportOpen}>
        <CollapsibleTrigger asChild>
          <Button
            type="button"
            variant="outline"
            className="flex h-auto w-full items-center justify-between gap-2 py-3 text-left font-semibold"
            data-testid="wizard-import-request-toggle"
          >
            <span>Import prepared request</span>
            <ChevronDown className={cn("h-4 w-4 shrink-0 transition-transform", importOpen ? "rotate-180" : "")} aria-hidden />
          </Button>
        </CollapsibleTrigger>
        <CollapsibleContent className="pt-3">
          <Card className="border-dashed border-neutral-300 bg-neutral-50/80 dark:border-neutral-600 dark:bg-neutral-950/40" data-testid="wizard-toml-import-card">
            <CardHeader>
              <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>Paste TOML or JSON</CardTitle>
              <CardDescription>
                Paste a prepared request in TOML or JSON format. ArchLucid validates fields, then pre-fills the wizard so
                you can review identity and constraints before continuing.
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
              <WizardFieldHint
                htmlFor="second-run-paste-textarea"
                label="Prepared request payload"
                hint="Paste JSON or TOML that matches SECOND_RUN or repo templates; ArchLucid validates and maps fields before you continue."
              />
              <Textarea
                data-testid="second-run-paste-textarea"
                value={secondRunPaste}
                onChange={(e) => setSecondRunPaste(e.target.value)}
                placeholder={`name = "My.Service"\ndescription = "At least ten characters describing goals."`}
                className={cn("min-h-[140px] font-mono", OPERATOR_TYPOGRAPHY.micro)}
                spellCheck={false}
              />
              <p className={cn("m-0 text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                Compatible with the{" "}
                <Link className={OPERATOR_LINK.nav} href="/help/review-packages">
                  review import
                </Link>{" "}
                schema.
              </p>
            </CardContent>
            <CardFooter>
              <Button type="button" variant="secondary" data-testid="second-run-apply-paste" onClick={applySecondRunPaste}>
                Apply import
              </Button>
            </CardFooter>
          </Card>
        </CollapsibleContent>
      </Collapsible>
    </WizardStepPanel>
  );
}
