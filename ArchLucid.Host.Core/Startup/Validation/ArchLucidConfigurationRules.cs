using ArchLucid.Core.Hosting;

using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.Host.Core.Startup.Validation.Rules;

namespace ArchLucid.Host.Core.Startup.Validation;

/// <summary>
/// Central rules for ArchLucid API configuration. Used for fail-fast startup validation before migrations.
/// </summary>
public static class ArchLucidConfigurationRules
{
    /// <summary>
    /// Collects human-readable configuration errors. Empty list means configuration is acceptable to start the host.
    /// </summary>
    public static IReadOnlyList<string> CollectErrors(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        List<string> errors = [];

        ArchLucidOptions archLucidOptions = ArchLucidConfigurationBridge.ResolveArchLucidOptions(configuration);

        SecureNowHostingConfigurationRules.Collect(configuration, errors);
        HostingModeTerraformLeafBindingRules.Collect(configuration, errors);
        StorageRules.Collect(configuration, archLucidOptions, errors);
        SqlTopologySecureNowCutoverRules.Collect(configuration, errors);
        SecureNowHostingBindingRules.Collect(configuration, archLucidOptions, errors);

        ProductionSafetyRules.CollectEphemeralStorageDisallowedInProductionLike(
            configuration,
            environment,
            archLucidOptions,
            errors);
        ProductionSafetyRules.CollectSingleCatalogDisallowedInProductionLike(configuration, environment, errors);
        ProductionSafetyRules.CollectDemoDisallowedInProductionProfile(configuration, errors, environment);
        ProductionSafetyRules.CollectScopeDerivationUnsafeInProductionLike(configuration, environment, errors);
        SqlConnectionCredentialRules.Collect(configuration, environment, archLucidOptions, errors);
        ArchLucidSecretProviderRules.Collect(configuration, environment, errors);
        CosmosPolyglotRules.Collect(configuration, environment, errors);
        AuthenticationRules.CollectApiKeyWhenEnabled(configuration, errors);
        AuthenticationRules.CollectJwtBearerLocalSigningKey(configuration, errors);
        AuthenticationRules.CollectSamlSpWhenEnabled(configuration, errors);
        AgentExecutionRules.Collect(configuration, errors);
        RealModeDeploymentFingerprintRules.Collect(configuration, environment, errors);
        LlmCompletionCacheRules.Collect(configuration, errors);
        SchemaValidationRules.Collect(configuration, errors);
        ContextIngestionRules.Collect(configuration, errors);
        BatchReplayRules.Collect(configuration, errors);
        ApiDeprecationRules.Collect(configuration, errors);
        DataArchivalRules.Collect(configuration, errors);
        HostLeaderElectionRules.Collect(configuration, errors);
        RetrievalRules.CollectEmbeddingCaps(configuration, errors);
        RetrievalRules.CollectVectorIndex(configuration, errors);
        RateLimitingRules.Collect(configuration, errors);
        ContentSafetyRules.Collect(configuration, environment, errors);
        HotPathCacheRules.Collect(configuration, environment, errors);
        BackgroundJobsRules.Collect(configuration, errors);
        ObservabilityRules.CollectOtlp(configuration, errors);
        ObservabilityRules.CollectPrometheus(configuration, errors);
        LlmTokenQuotaRules.Collect(configuration, errors);
        LlmDailyTenantBudgetRules.Collect(configuration, errors);
        LlmMonthlyTenantDollarBudgetRules.Collect(configuration, errors);
        E2EHarnessRules.Collect(configuration, environment, errors);

        errors.AddRange(
            ProductionDangerousMisconfigurationLint.DescribeFailFastFindings(configuration, environment.EnvironmentName)
                .Select(finding => $"[{finding.RuleName}] {finding.Message}"));

        if (!environment.IsProduction())
            return errors;

        AuthenticationRules.CollectProductionApiKeyDevelopmentBypassDisallowed(configuration, errors);

        SqlFailoverRules.Collect(configuration, environment, archLucidOptions, errors);

        AuthenticationRules.CollectProductionApiKeyPlaceholders(configuration, errors);

        ArchLucidHostingRole hostingRole = HostingRoleResolver.Resolve(configuration);

        if (hostingRole == ArchLucidHostingRole.Worker)
        {
            ProductionSafetyRules.CollectWebhookSecrets(configuration, errors);
            ProductionSafetyRules.CollectTransactionalEmailAcs(configuration, errors);
            ProductionSafetyRules.CollectBillingStripeSecret(configuration, errors);
            BillingProductionSafetyRules.CollectStripeTestKeyDisallowedInProduction(configuration, errors);
            BillingProductionSafetyRules.CollectStripeLiveKeyRequiresWebhookSigningSecret(configuration, errors);
            BillingProductionSafetyRules.CollectAzureMarketplaceLandingPageUrl(configuration, errors);
            BillingProductionSafetyRules.CollectAzureMarketplaceWebhookUrl(configuration, errors);
            BillingProductionSafetyRules.CollectAzureMarketplaceGaRequiresOfferId(configuration, errors);
            ProductionSafetyRules.CollectAzureDevOpsPersonalAccessTokenKeyVaultReference(configuration, errors);
            ProductionSafetyRules.CollectAzureDevOpsArchLucidApiKeyKeyVaultReference(configuration, errors);
            ProductionSafetyRules.CollectIntegrationEventsServiceBusConnectionStringKeyVaultReference(configuration, errors);
            ContainerJobsOffloadRules.Collect(configuration, environment, hostingRole, errors);
            AuthenticationRules.CollectProductionAuthModes(configuration, errors);
            AuthenticationRules.CollectProductionApiKeyScopeBinding(configuration, errors);

            return errors;
        }

        ProductionSafetyRules.CollectCors(configuration, errors);
        ProductionSafetyRules.CollectWebhookSecrets(configuration, errors);
        ProductionSafetyRules.CollectTrialAuthExternalId(configuration, errors);
        ProductionSafetyRules.CollectTransactionalEmailAcs(configuration, errors);
        ProductionSafetyRules.CollectBillingStripeSecret(configuration, errors);
        BillingProductionSafetyRules.CollectStripeTestKeyDisallowedInProduction(configuration, errors);
        BillingProductionSafetyRules.CollectStripeLiveKeyRequiresWebhookSigningSecret(configuration, errors);
        BillingProductionSafetyRules.CollectAzureMarketplaceLandingPageUrl(configuration, errors);
        BillingProductionSafetyRules.CollectAzureMarketplaceWebhookUrl(configuration, errors);
        BillingProductionSafetyRules.CollectAzureMarketplaceGaRequiresOfferId(configuration, errors);
        ProductionSafetyRules.CollectAzureDevOpsPersonalAccessTokenKeyVaultReference(configuration, errors);
        ProductionSafetyRules.CollectAzureDevOpsArchLucidApiKeyKeyVaultReference(configuration, errors);
        ProductionSafetyRules.CollectIntegrationEventsServiceBusConnectionStringKeyVaultReference(configuration, errors);
        AuthenticationRules.CollectProductionAuthModes(configuration, errors);
        AuthenticationRules.CollectProductionApiKeyScopeBinding(configuration, errors);

        return errors;
    }

    /// <summary>
    ///     After startup validation succeeds, logs a single INFO when <c>AgentExecution:Mode=Real</c> and Azure OpenAI
    ///     credentials are present (operator confirmation for the first-real-value Docker overlay path).
    /// </summary>
    public static void LogAgentExecutionRealModeInformation(IConfiguration configuration, ILogger logger) =>
        AgentExecutionRules.LogInformationWhenRealModeConfigured(configuration, logger);

    /// <summary>
    ///     Logs non-fatal configuration warnings after startup validation succeeds (e.g. Staging SQL auth hygiene).
    /// </summary>
    public static void LogConfigurationWarnings(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger logger)
    {
        SqlConnectionCredentialRules.LogStagingWarningsIfPresent(configuration, environment, logger);
    }
}
