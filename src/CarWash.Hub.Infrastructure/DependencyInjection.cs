using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Options;
using CarWash.Hub.Application.Features.Alerts;
using CarWash.Hub.Application.Features.Auth;
using CarWash.Hub.Application.Features.Dashboard;
using CarWash.Hub.Application.Features.DeviceSettings;
using CarWash.Hub.Application.Features.MachineStarts;
using CarWash.Hub.Application.Features.Processing;
using CarWash.Hub.Infrastructure.Auth;
using CarWash.Hub.Infrastructure.Email;
using CarWash.Hub.Infrastructure.Localization;
using CarWash.Hub.Infrastructure.Processing;
using CarWash.Hub.Infrastructure.Services;
using CarWash.Hub.Infrastructure.Workers;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Infrastructure;

/// <summary>
/// Composition root for the Infrastructure layer.
/// </summary>
/// <remarks>Layer: Infrastructure.</remarks>
public static class DependencyInjection
{
    /// <summary>The Data Protection application name of the dashboard and API host.</summary>
    public const string DashboardApplicationName = "CarWash.Hub";

    /// <summary>
    /// Registers Infrastructure-layer services: client-key authentication, localization, the
    /// current-user accessor, the clock, the machine access scope, password hashing, the business
    /// time zone, Data Protection, e-mail and the background workers.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="configuration">Application configuration, used to bind strongly-typed options.</param>
    /// <returns>The same <paramref name="services"/> instance, for chaining.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // The background processing signals first: the core below only fills in what is missing.
        AddBackgroundProcessing(services, configuration);
        services.AddHostCoreInfrastructure(configuration, DashboardApplicationName);

        services.AddOptions<SignInOptions>()
            .Bind(configuration.GetSection(SignInOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ActivityOptions>()
            .Bind(configuration.GetSection(ActivityOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AlertOptions>()
            .Bind(configuration.GetSection(AlertOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddClientKeyAuthentication(configuration);
        services.AddConfiguredLocalization();

        AddEmail(services, configuration);

        return services;
    }

    /// <summary>
    /// Registers what any host needs for <c>AddApplication()</c> and <c>AddPersistence()</c> to
    /// work: the current-user accessor, the clock, the business time zone, password hashing, string
    /// localization, the in-process processing signals and Data Protection keys kept in the database.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <param name="dataProtectionApplicationName">
    /// Isolates this host's protected payloads (cookies, antiforgery tokens) from every other host
    /// sharing the key ring in the same database.
    /// </param>
    /// <returns>The same <paramref name="services"/>, for chaining.</returns>
    /// <remarks>
    /// The public site calls this and nothing else from Infrastructure: it must not get client-key
    /// authentication, the fallback authorization policy or the background workers.
    /// </remarks>
    public static IServiceCollection AddHostCoreInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string dataProtectionApplicationName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataProtectionApplicationName);

        services.AddHttpContextAccessor();

        // Scoped: all three describe the current request, or the current dashboard operation.
        services.TryAddScoped<CurrentPrincipalHolder>();
        services.TryAddScoped<ICurrentUserService, CurrentUserService>();
        services.TryAddScoped<IMachineAccessScopeProvider, UserMachineAccessScopeProvider>();

        // Singletons: stateless and thread-safe.
        services.TryAddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.TryAddSingleton<IPasswordHasher, PasswordHasherAdapter>();
        services.TryAddSingleton<IBusinessTimeZone, BusinessTimeZone>();

        services.AddOptions<DashboardOptions>()
            .Bind(configuration.GetSection(DashboardOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // The Application layer declares the SharedResource marker and owns the .resx files;
        // ResourcesPath names the folder inside that assembly where they are embedded.
        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.TryAddScoped<ILocalizationService, LocalizationService>();

        // No dashboard in this host until one registers itself; the worker publishes regardless.
        services.TryAddSingleton<IDashboardEventPublisher, NullDashboardEventPublisher>();

        // In-memory signals between ingestion, the dashboard and the worker. A host without the
        // worker never waits on them; registering them keeps every Application service resolvable.
        services.TryAddSingleton<ChannelProcessingTrigger>();
        services.TryAddSingleton<IMessageProcessingTrigger>(provider => provider.GetRequiredService<ChannelProcessingTrigger>());
        services.TryAddSingleton<IDeviceSettingsSignal, DeviceSettingsSignal>();
        services.TryAddSingleton<ProcessingMonitor>();
        services.TryAddSingleton<IProcessingMonitor>(provider => provider.GetRequiredService<ProcessingMonitor>());

        AddDatabaseDataProtection(services, dataProtectionApplicationName);
        return services;
    }

    // Cookies and antiforgery tokens are encrypted with these keys. Kept in the database: on shared
    // IIS the default in-memory ring is lost on every application pool recycle, which would sign
    // everyone out several times a day. Hosts sharing the database share the key ring - the
    // supported model - and the application name keeps each host's payloads its own.
    private static void AddDatabaseDataProtection(IServiceCollection services, string applicationName)
    {
        services.AddDataProtection().SetApplicationName(applicationName);

        services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider =>
            new ConfigureOptions<KeyManagementOptions>(options =>
                options.XmlRepository = new DatabaseXmlRepository(provider.GetRequiredService<IServiceScopeFactory>())));
    }

    // The SMTP account, and the worker that notices contact requests from the public site.
    private static void AddEmail(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ContactNotificationOptions>()
            .Bind(configuration.GetSection(ContactNotificationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddHostedService<ContactRequestWorker>();
    }

    private static void AddBackgroundProcessing(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ProcessingOptions>()
            .Bind(configuration.GetSection(ProcessingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<BackgroundWorkerOptions>()
            .Bind(configuration.GetSection(BackgroundWorkerOptions.SectionName));

        services.AddOptions<DeviceSettingsOptions>()
            .Bind(configuration.GetSection(DeviceSettingsOptions.SectionName))
            .Validate(options => options.ReconcileIntervalSeconds is >= 5 and <= 3600, "DeviceSettings:ReconcileIntervalSeconds must be from 5 to 3600.")
            .ValidateOnStart();

        services.AddOptions<MachineStartOptions>()
            .Bind(configuration.GetSection(MachineStartOptions.SectionName))
            .Validate(
                options => options.CollectWithinSeconds is >= 15 and <= 600
                           && options.ConfirmWithinSeconds is >= 15 and <= 600
                           && options.OnlineWithinSeconds is >= 30 and <= 600,
                "MachineStart: CollectWithinSeconds and ConfirmWithinSeconds must be from 15 to 600, and OnlineWithinSeconds from 30 to 600.")
            .ValidateOnStart();

        // Singletons shared by ingestion (which signals) and the worker (which waits and reports).
        services.TryAddSingleton<ChannelProcessingTrigger>();
        services.TryAddSingleton<IMessageProcessingTrigger>(provider => provider.GetRequiredService<ChannelProcessingTrigger>());
        services.TryAddSingleton<IDeviceSettingsSignal, DeviceSettingsSignal>();
        services.TryAddSingleton<ProcessingMonitor>();
        services.TryAddSingleton<IProcessingMonitor>(provider => provider.GetRequiredService<ProcessingMonitor>());

        // Always registered; it checks BackgroundWorkers:Enabled when it starts, once the host's
        // configuration - a test host's overrides included - is complete.
        services.AddHostedService<MachineStateWorker>();
    }
}
