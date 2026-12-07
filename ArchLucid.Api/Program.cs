using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;

using ArchLucid.Api.Auth.Models;
using ArchLucid.Api.Auth.Services;
using ArchLucid.Api.Configuration;
using ArchLucid.Api.Demo;
using ArchLucid.Api.Hosting;
using ArchLucid.Api.Startup;
using ArchLucid.Api.Security;
using ArchLucid.Persistence.Connections;
using ArchLucid.Api.Workers;
using ArchLucid.Application.Governance.Preview;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Hosting;
using ArchLucid.Core.Http;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Auth.Services;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.Host.Core.Http;
using ArchLucid.Host.Core.Startup;
using ArchLucid.Host.Core.Startup.Diagnostics;
using ArchLucid.Host.Core.Startup.Validation;

using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;

using Serilog;

namespace ArchLucid.Api;

[ExcludeFromCodeCoverage(Justification =
    "Application startup wiring; tested via integration tests against WebApplicationFactory.")]
public partial class Program
{
    // Stable only inside this process; distinguishes restarted replicas in mixed log streams.
    private static readonly string ColdStartProcessBootId = Guid.NewGuid().ToString("N");

    public static async Task Main(string[] args)
    {
        long processStartupTimestamp = Stopwatch.GetTimestamp();
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        long builderCreatedTimestamp = Stopwatch.GetTimestamp();

        // Configuration layering (lowest → highest for the same key):
        // 1. WebApplication defaults — appsettings.json (pilot-minimal product defaults) then appsettings.{Environment}.json
        // 2. Optional appsettings.Pilot.json — scale-honest pilot profile (TB-2082); skipped in Development so local appsettings.Development.json is not clobbered
        // 3. Optional appsettings.Advanced.json / appsettings.SaaS.json — feature-grouped tuning (QuickScan, DR fallback, retrieval, workers)
        // 4. AddEnvironmentVariables() — deployment/CI overrides beat Pilot/Advanced/SaaS overlays
        // 5. In-memory bridges — AzureOpenAiEnvironmentConfigurationBridge, ArchitectureRunCreationConfigurationBridge
        // See docs/library/CONFIGURATION_REFERENCE.md and docs/architecture/architecture_diagrams/archlucid-config-precedence.mmd.
        if (!builder.Environment.IsDevelopment())
        {
            builder.Configuration.AddJsonFile(
                Path.Combine(builder.Environment.ContentRootPath, "appsettings.Pilot.json"),
                optional: true,
                reloadOnChange: true);
        }

        builder.Configuration.AddJsonFile(
            Path.Combine(builder.Environment.ContentRootPath, "appsettings.Advanced.json"),
            optional: true,
            reloadOnChange: true);

        builder.Configuration.AddJsonFile(
            Path.Combine(builder.Environment.ContentRootPath, "appsettings.SaaS.json"),
            optional: true,
            reloadOnChange: true);

        // Pilot/Advanced/SaaS JSON load before environment variables so deployment and CI env overrides still win.
        builder.Configuration.AddEnvironmentVariables();

        AzureOpenAiEnvironmentConfigurationBridge.Apply(builder.Configuration);
        ArchitectureRunCreationConfigurationBridge.Apply(builder.Configuration);

        // DAST / defense in depth: omit Kestrel "Server" version token (ZAP 10036); TLS identity lives at the ingress.
        builder.WebHost.ConfigureKestrel(static options => options.AddServerHeader = false);

        builder.AddArchLucidGracefulShutdown();

        ArchLucidSerilogConfiguration.Configure(builder, "ArchLucid.Api");

        ArchLucidHostingRole hostingRole = HostingRoleResolver.Resolve(builder.Configuration);

        // Add services to the container. Health check registrations (including AddSqlServer for SQL storage)
        // are completed in AddArchLucidApplicationServices via ArchLucid.Host.Composition.
        builder.Services.AddHealthChecks();

        builder.Services.AddArchLucidMvc(builder.Configuration);

        using (ILoggerFactory authSafetyLoggerFactory = LoggerFactory.Create(logging =>
               {
                   logging.ClearProviders();
                   logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
                   logging.AddConsole();
               }))
        {
            Microsoft.Extensions.Logging.ILogger authSafetyLogger =
                authSafetyLoggerFactory.CreateLogger("AuthSafetyGuard");
            AuthSafetyGuard.GuardAllDevelopmentBypasses(builder.Configuration, builder.Environment, authSafetyLogger);
        }

        builder.Services.AddHttpContextAccessor();
        // Singleton: resolves scope from IHttpContextAccessor (or ambient overrides). IAgentCompletionClient is scoped; handlers receive per-request instances while this provider stays stateless.
        builder.Services.AddSingleton<IScopeContextProvider, HttpScopeContextProvider>();
        builder.Services.AddArchLucidAuth(builder.Configuration);
        builder.Services.AddArchLucidSaml2IfEnabled(builder.Configuration, builder.Environment);
        builder.Services.AddArchLucidAuthorization();
        builder.Services.AddScoped<IEvidenceEntitlementAuthority, ScimProjectEvidenceEntitlementAuthority>();
        builder.Services.AddSingleton(TimeProvider.System);
        // FND-010: only a committed SQL journal write can satisfy the audit gate.
        // Missing persistence fails closed instead of falling back to logging.
        builder.Services.AddScoped<ICentralAuthorizationAudit>(provider =>
        {
            ISqlConnectionFactory? sql = provider.GetService<ISqlConnectionFactory>();
            return sql is null
                ? new UnavailableCentralAuthorizationAudit()
                : new SqlCentralAuthorizationAudit(sql);
        });
        builder.Services.AddScoped<ITrustedWorkerIdentity, DenyUnconfiguredWorkerIdentity>();
        builder.Services.AddScoped<WorkerAuthorizationAdapter>();
        builder.Services.AddScoped<IRemediationApprovalAuthority, DenyUnconfiguredRemediationApproval>();
        builder.Services.AddScoped<ICentralAuthorizationDecisions, CentralAuthorizationDecisions>();
        builder.Services.AddProvisionedRuntimeTelemetry();
        builder.Services.AddScoped<EvidenceReadAuthorizationGate>();

        builder.Services.AddArchLucidOpenTelemetry(
            builder.Configuration,
            builder.Environment,
            "ArchLucid.Api");
        builder.Services.AddArchLucidRateLimiting(builder.Configuration);
        builder.Services.Configure<E2EHarnessOptions>(builder.Configuration.GetSection(E2EHarnessOptions.SectionName));
        builder.Services.AddArchLucidCors(builder.Configuration);
        builder.Services.AddArchLucidResponseCompression();
        builder.Services.AddArchLucidOutputCache();
        builder.Services.Configure<ArchitectureRunCreationPayloadLimitsOptions>(
            builder.Configuration.GetSection(ArchitectureRunCreationPayloadLimitsOptions.SectionName));
        builder.Services.AddArchLucidApplicationServices(builder.Configuration, hostingRole);
        builder.Services.AddHostedService<DemoSeedStartupHostedService>();

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.Configure<ControllerReadPathWarmupOptions>(
                builder.Configuration.GetSection(ControllerReadPathWarmupOptions.SectionPath));
            builder.Services.AddHttpClient(
                ControllerReadPathWarmupHostedService.HttpClientName,
                (sp, client) =>
                {
                    ControllerReadPathWarmupOptions opts =
                        sp.GetRequiredService<IOptionsMonitor<ControllerReadPathWarmupOptions>>().CurrentValue;
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                    client.Timeout = opts.GetEffectiveRequestTimeout();
                })
                .ConfigureArchLucidOutboundSocketsHandler(OutboundHttpSocketsHandlerProfile.InternalLoopback);
            builder.Services.AddHostedService<ControllerReadPathWarmupHostedService>();
        }

        if (hostingRole == ArchLucidHostingRole.Api)
        {
            builder.Services.AddHostedService<RetentionPurgeWorker>();
            builder.Services.AddHostedService<TenantErasurePurgeWorker>();
            builder.Services.AddHostedService<SampleRunTtlPurgeWorker>();
            builder.Services.AddHostedService<DraftIntakeReaperWorker>();
        }

        if (hostingRole != ArchLucidHostingRole.Worker)
            builder.Services.AddHostedService<SamlCertExpiryNotificationHostedService>();

        builder.Services.AddArchLucidApiWebLayerServices(builder.Configuration);
        if (hostingRole != ArchLucidHostingRole.Worker)
            builder.Services.AddStagingStorageObservation(builder.Configuration, builder.Environment);
        builder.Services.AddScoped<IGovernancePreviewService, GovernancePreviewService>();
        builder.Services.AddScoped<QuickStartService>();
        builder.Services.AddScoped<OperatorDemoReviewService>();

        if (builder.Configuration.GetValue("Demo:Enabled", false))
        {
            builder.Services.AddHttpClient(
                TrialFunnelHealthProbe.HttpClientName,
                static client =>
                {
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                    client.Timeout = TimeSpan.FromSeconds(OutboundHttpClientTimeoutSeconds.InternalLoopbackProbe);
                })
                .ConfigureArchLucidOutboundSocketsHandler(OutboundHttpSocketsHandlerProfile.InternalLoopback);
            builder.Services.AddHostedService<TrialFunnelHealthProbe>();
        }

        long registrationCompletedTimestamp = Stopwatch.GetTimestamp();
        WebApplication app = builder.Build();
        long applicationBuiltTimestamp = Stopwatch.GetTimestamp();
        TimeProvider timeProvider = app.Services.GetRequiredService<TimeProvider>();
        // Stable structured events for hosted cold-start log correlation. No credentials,
        // connection strings or tenant details are recorded.
        LogColdStartPhase(app.Logger, timeProvider, app.Environment.EnvironmentName, "builder-create",
            processStartupTimestamp, builderCreatedTimestamp);
        LogColdStartPhase(app.Logger, timeProvider, app.Environment.EnvironmentName, "service-registration",
            builderCreatedTimestamp, registrationCompletedTimestamp);
        LogColdStartPhase(app.Logger, timeProvider, app.Environment.EnvironmentName, "application-build",
            registrationCompletedTimestamp, applicationBuiltTimestamp);

        ConsoleHangDiagnostics.UseLogger(
            app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("ArchLucid.HangDiagnostics"));

        ArchLucidLegacyConfigurationWarnings.LogIfLegacyKeysPresent(app.Configuration, app.Logger);
        ContentSafetyConfigurationWarnings.LogIfProductionLikeFailOpenSdkSettingIsIgnored(
            app.Configuration,
            app.Environment,
            app.Logger);

        // ADR 0030 PR A3 (2026-04-24): Coordinator:LegacyRunCommitPath was retired together with the
        // legacy ArchitectureRunCommitOrchestrator + RunCommitPathSelector + LegacyRunCommitPathOptions.
        // The authority-driven commit orchestrator is now the only IArchitectureRunCommitOrchestrator
        // implementation. If the configuration key is still present, it is now warned about by
        // ArchLucidLegacyConfigurationWarnings (legacy-keys path), not here.

        IReadOnlyList<string> configurationErrors = ArchLucidConfigurationRules.CollectErrors(
            app.Configuration,
            app.Environment);

        if (configurationErrors.Count > 0)
        {
            StartupConfigurationFailureLogger.LogCriticalAndThrow(configurationErrors, app.Logger);
        }

        ArchLucidConfigurationRules.LogAgentExecutionRealModeInformation(app.Configuration, app.Logger);

        ArchLucidConfigurationRules.LogConfigurationWarnings(app.Configuration, app.Environment, app.Logger);

        ProductionLikeHostingMisconfigurationAdvisor.LogWarningsIfPresent(
            app.Logger,
            app.Configuration,
            app.Environment);

        ArchLucidAuthOptions authBound = ArchLucidAuthConfigurationBridge.Resolve(app.Configuration);

        if (!app.Environment.IsProduction()
            && string.Equals(authBound.Mode, "JwtBearer", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(authBound.JwtSigningPublicKeyPemPath.Trim()))

            if (app.Logger.IsEnabled(LogLevel.Warning))

                app.Logger.LogWarning(
                    "ArchLucidAuth:JwtSigningPublicKeyPemPath is set: JWTs are validated with a local RSA public key (CI / local E2E). Use Entra authority + metadata in real environments.");

        StartupConfigurationDiagnostics.LogIfEnabled(
            app.Logger,
            app.Configuration,
            app.Environment,
            typeof(Program).Assembly);

        long persistenceStartTimestamp = Stopwatch.GetTimestamp();
        try
        {
            await ArchLucidPersistenceStartup.RunSchemaBootstrapMigrationsAndOptionalDemoSeedAsync(app);
        }
        finally
        {
            LogColdStartPhase(app.Logger, timeProvider, app.Environment.EnvironmentName, "persistence-bootstrap",
                persistenceStartTimestamp, Stopwatch.GetTimestamp());
        }

        if (app.Logger.IsEnabled(LogLevel.Information))

            app.Logger.LogInformation("ArchLucid API starting request pipeline.");

        // Serilog request completion events: wired after UseRouting/UseCors (see PipelineExtensions) and before
        // authentication plus mapped endpoints so method/path/status/elapsed capture API handling downstream.
        app.UseArchLucidPipelineBeforeSerilogRequestLogging();
        app.UseSerilogRequestLogging(ArchLucidSerilogRequestLogging.ConfigureRequestLogging);
        app.UseArchLucidPipelineAfterSerilogRequestLogging();

        long hostRunStartTimestamp = Stopwatch.GetTimestamp();
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            LogColdStartPhase(app.Logger, timeProvider, app.Environment.EnvironmentName, "host-start",
                hostRunStartTimestamp, Stopwatch.GetTimestamp());
            IServer server = app.Services.GetRequiredService<IServer>();
            IServerAddressesFeature? addressesFeature = server.Features.Get<IServerAddressesFeature>();
            ICollection<string> addresses = addressesFeature?.Addresses ?? Array.Empty<string>();

            if (addresses.Count == 0)
            {
                app.Logger.LogInformation("ArchLucid API started.");

                return;
            }

            foreach (string address in addresses)
                app.Logger.LogInformation("ArchLucid API listening on {Address}", address);
        });

        await app.RunAsync();
    }

    // Serilog is imported at file scope, so ILogger must be the MEL type here.
    private static void LogColdStartPhase(
        Microsoft.Extensions.Logging.ILogger logger,
        TimeProvider timeProvider,
        string environment,
        string phase,
        long start,
        long end)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(timeProvider);
        DateTimeOffset recordedUtc = timeProvider.GetUtcNow();
        logger.LogInformation(
            "ArchLucidColdStartPhase RecordedUtc={RecordedUtc} RecordedUnixMs={RecordedUnixMs} ProcessBootId={ProcessBootId} BuildCommitSha={BuildCommitSha} Phase={Phase} DurationMs={DurationMs} Environment={Environment}",
            recordedUtc, recordedUtc.ToUnixTimeMilliseconds(),
            ColdStartProcessBootId,
            Environment.GetEnvironmentVariable("ARCHLUCID_BUILD_COMMIT_SHA") ?? "unknown",
            phase, Math.Round(Stopwatch.GetElapsedTime(start, end).TotalMilliseconds, 3),
            environment);
    }
}

public partial class Program;
