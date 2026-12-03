"use client";
import { cn } from "@/lib/utils";
import { useCallback, useEffect, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { OPERATOR_FORM_FIELD_STACK_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { Controller, useController, useFormContext } from "react-hook-form";

import { AdvancedOptionsAccordion } from "@/components/AdvancedOptionsAccordion";
import { WorkspaceSystemNameAvailabilityFeedback } from "@/components/intake/WorkspaceSystemNameAvailabilityFeedback";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Separator } from "@/components/ui/separator";
import { WizardFieldError } from "@/components/wizard/WizardFieldError";
import { WizardFieldHint } from "@/components/wizard/WizardFieldHint";
import { WizardStepPanel } from "@/components/wizard/WizardStepPanel";
import { useWorkspaceSystemNameAvailability } from "@/hooks/use-workspace-system-name-availability";
import {
  CLOUD_NEUTRAL_PRIMARY_COPY,
  WIZARD_CLOUD_PROVIDER_OPTIONS,
} from "@/lib/cloud-neutral-primary-copy";
import { GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL } from "@/lib/guided-intake-copy";
import { readPriorRunIdFromSearch } from "@/lib/second-review-prior-package";
import type { WizardFormValues } from "@/lib/wizard-schema";
import { useWizardAiSuggestedFields } from "@/lib/wizard-ai-suggested-fields";
import { WIZARD_PARSED_FROM_BRIEF_CONFIRM } from "@/lib/wizard-parsed-from-brief-copy";
import {
  parseWizardStepIdentityAdvancedOpenFromSearch,
  wizardStepIdentityAdvancedDisclosureHrefFromSearch,
} from "@/lib/wizard/wizard-step-identity-advanced-disclosure-url";

const ENVIRONMENT_OPTIONS = [
  { value: "staging", label: "Staging" },
  { value: "production", label: "Production" },
  { value: "development", label: "Development" },
  { value: "sandbox", label: "Sandbox" },
] as const;

/** Shared with Environment + Cloud selects so the wizard matches Input focus/border weight. */
const wizardSelectTriggerClassName =
  "w-full max-w-md border-neutral-200/90 bg-white text-left shadow-sm transition-colors hover:border-neutral-300 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--al-accent-border-focus)] dark:border-neutral-600 dark:bg-neutral-950/40 dark:hover:border-neutral-500";

/**
 * Step 2: system name, environment, cloud target (None, Azure, Aws, or Gcp).
 */
export function WizardStepIdentity() {
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const wizardStepIdentityAdvancedOpenParam = searchParams.get("wizardStepIdentityAdvancedOpen");
  const [identityAdvancedOpen, setIdentityAdvancedOpenState] = useState(() =>
    parseWizardStepIdentityAdvancedOpenFromSearch(wizardStepIdentityAdvancedOpenParam),
  );
  const syncIdentityAdvancedOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        wizardStepIdentityAdvancedDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );
  const setIdentityAdvancedOpen = useCallback(
    (open: boolean) => {
      setIdentityAdvancedOpenState(open);
      syncIdentityAdvancedOpenToUrl(open);
    },
    [syncIdentityAdvancedOpenToUrl],
  );

  useEffect(() => {
    setIdentityAdvancedOpenState(parseWizardStepIdentityAdvancedOpenFromSearch(wizardStepIdentityAdvancedOpenParam));
  }, [wizardStepIdentityAdvancedOpenParam]);

  const priorRunId = readPriorRunIdFromSearch(searchParams);
  const { register, control, formState, clearErrors, watch, setError } = useFormContext<WizardFormValues>();
  const { isAiSuggested } = useWizardAiSuggestedFields();
  const { errors } = formState;
  // Presets can reset the form while this step is mounted. A controlled field stays
  // bound even when React Compiler reuses the previous render's registration props.
  const { field: systemNameField } = useController({
    control,
    name: "systemName",
    defaultValue: "",
  });
  const systemNameValue = systemNameField.value;
  const environmentValue = watch("environment") ?? "";
  const cloudProviderValue = watch("cloudProvider") ?? "";
  const systemNameAvailability = useWorkspaceSystemNameAvailability({
    systemName: systemNameValue,
    excludeRunId: priorRunId,
    minTrimmedLength: 2,
  });
  const systemErr = errors.systemName?.message;
  const systemNameConflict =
    systemNameAvailability.validationReady &&
    !systemNameAvailability.isAvailable &&
    systemNameAvailability.conflictMessage !== null;

  useEffect(() => {
    if (systemNameAvailability.blocksSubmit && systemNameAvailability.conflictMessage !== null) {
      setError("systemName", {
        type: "availability",
        message: systemNameAvailability.conflictMessage,
      });

      return;
    }

    if (errors.systemName?.type === "availability") {
      clearErrors("systemName");
    }
  }, [
    clearErrors,
    errors.systemName?.type,
    setError,
    systemNameAvailability.blocksSubmit,
    systemNameAvailability.conflictMessage,
  ]);

  const priorErr = errors.priorManifestVersion?.message;
  const environmentErr = errors.environment?.message;
  const cloudErr = errors.cloudProvider?.message;

  return (
    <WizardStepPanel title="System identity" description="Names and deployment targets for this architecture request.">
      <div className="space-y-6">
        <div className={OPERATOR_FORM_FIELD_STACK_CLASS}>
          <WizardFieldHint
            htmlFor="wizard-systemName"
            label={GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL}
            hint="Short project slug, e.g. OrderService. Used as the ingestion project ID."
          />
          <Input
            id="wizard-systemName"
            autoComplete="off"
            aria-invalid={(systemErr != null && String(systemErr).length > 0) || systemNameConflict}
            aria-describedby={
              systemErr || systemNameConflict ? "err-wizard-systemName wizard-system-name-availability" : undefined
            }
            {...systemNameField}
            value={systemNameValue}
            onChange={(event) => {
              systemNameField.onChange(event.currentTarget.value);
              clearErrors("systemName");
            }}
          />
          <WizardFieldError id="err-wizard-systemName" message={systemErr != null ? String(systemErr) : undefined} />
          <WorkspaceSystemNameAvailabilityFeedback
            availability={systemNameAvailability}
            testId="wizard-system-name-availability"
          />
          <p className={cn("mt-1 text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)} data-testid="wizard-system-name-starter-line">
            Start with a short, recognizable name — you can change it before submitting.
          </p>
          <p className={cn("mt-1 text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
            {systemNameValue.trim().length} characters (minimum 2)
          </p>
          {isAiSuggested("systemName", systemNameValue) ? (
            <p className={cn("mt-1 text-violet-800 dark:text-violet-200", OPERATOR_TYPOGRAPHY.helper)}>
              {WIZARD_PARSED_FROM_BRIEF_CONFIRM}
            </p>
          ) : null}
        </div>

        <div className={OPERATOR_FORM_FIELD_STACK_CLASS}>
          <WizardFieldHint
            htmlFor="wizard-environment"
            label="Environment"
            hint="Lifecycle stage for this request (sandbox through production). Agents use it to judge blast radius and rollout risk."
          />
          <Controller
            name="environment"
            control={control}
            render={({ field }) => (
              <Select
                value={field.value}
                onValueChange={(v) => {
                  clearErrors("environment");
                  field.onChange(v);
                }}
              >
                <SelectTrigger id="wizard-environment" className={wizardSelectTriggerClassName}>
                  <SelectValue placeholder="Environment was not stored." />
                </SelectTrigger>
                <SelectContent>
                  {ENVIRONMENT_OPTIONS.map((opt) => (
                    <SelectItem key={opt.value} value={opt.value}>
                      {opt.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            )}
          />
          <WizardFieldError
            id="err-wizard-environment"
            message={environmentErr != null ? String(environmentErr) : undefined}
          />
          {isAiSuggested("environment", environmentValue) ? (
            <p className={cn("mt-1 text-violet-800 dark:text-violet-200", OPERATOR_TYPOGRAPHY.helper)}>
              {WIZARD_PARSED_FROM_BRIEF_CONFIRM}
            </p>
          ) : null}
        </div>

        <div className={OPERATOR_FORM_FIELD_STACK_CLASS}>
          <WizardFieldHint
            htmlFor="wizard-cloud-provider"
            label="Cloud target"
            hint={`${CLOUD_NEUTRAL_PRIMARY_COPY.wizardCloudTargetHint} Evidence-only (no cloud target) is the default until you choose Azure, AWS, or GCP.`}
          />
          <Controller
            name="cloudProvider"
            control={control}
            render={({ field }) => (
              <Select
                value={field.value}
                onValueChange={(v) => {
                  clearErrors("cloudProvider");
                  field.onChange(v);
                }}
              >
                <SelectTrigger id="wizard-cloud-provider" className={wizardSelectTriggerClassName}>
                  <SelectValue placeholder="Cloud target was not stored." />
                </SelectTrigger>
                <SelectContent className="border-neutral-200/90 dark:border-neutral-600">
                  <SelectItem value="None">{WIZARD_CLOUD_PROVIDER_OPTIONS.none}</SelectItem>
                  <SelectItem value="Aws">{WIZARD_CLOUD_PROVIDER_OPTIONS.aws}</SelectItem>
                  <SelectItem value="Gcp">{WIZARD_CLOUD_PROVIDER_OPTIONS.gcp}</SelectItem>
                  <SelectItem value="Azure">{WIZARD_CLOUD_PROVIDER_OPTIONS.azure}</SelectItem>
                </SelectContent>
              </Select>
            )}
          />
          <WizardFieldError
            id="err-wizard-cloud"
            message={cloudErr != null ? String(cloudErr) : undefined}
          />
          <p className={cn("mt-1 text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
            {CLOUD_NEUTRAL_PRIMARY_COPY.wizardCloudTargetHint}
          </p>
          {isAiSuggested("cloudProvider", cloudProviderValue) ? (
            <p className={cn("mt-1 text-violet-800 dark:text-violet-200", OPERATOR_TYPOGRAPHY.helper)}>
              {WIZARD_PARSED_FROM_BRIEF_CONFIRM}
            </p>
          ) : null}
        </div>

        <Separator />

        <AdvancedOptionsAccordion open={identityAdvancedOpen} onOpenChange={setIdentityAdvancedOpen}>
          <div>
            <WizardFieldHint
              htmlFor="wizard-priorManifest"
              label="Prior review record version (optional)"
              hint="Leave blank for greenfield. Enter a version string to use as baseline for incremental changes."
            />
            <Input
              id="wizard-priorManifest"
              autoComplete="off"
              aria-invalid={priorErr != null && String(priorErr).length > 0}
              aria-describedby={priorErr ? "err-wizard-priorManifest" : undefined}
              {...register("priorManifestVersion", {
                onChange: () => {
                  clearErrors("priorManifestVersion");
                },
              })}
            />
            <WizardFieldError id="err-wizard-priorManifest" message={priorErr != null ? String(priorErr) : undefined} />
          </div>
        </AdvancedOptionsAccordion>
      </div>
    </WizardStepPanel>
  );
}
