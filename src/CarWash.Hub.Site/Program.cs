using System.Globalization;
using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using CarWash.Hub.Application;
using CarWash.Hub.Application.Common.Options;
using CarWash.Hub.Infrastructure;
using CarWash.Hub.Persistence;
using CarWash.Hub.Site.Hosting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.Extensions.WebEncoders;
using Microsoft.Extensions.Options;
using Serilog;

// A logger before the host is built: configuration, options validation and the database can all
// fail during build, and those failures must be written somewhere.
Log.Logger = new LoggerConfiguration().MinimumLevel.Information().Enrich.FromLogContext().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Kestrel adds its Server header after the application's own headers; IIS removes its own
    // through web.config. Neither is worth publishing.
    builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

    builder.Services.AddSerilog((services, configuration) => configuration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "CarWash.Hub.Site")
        .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName));

    // Arabic written as itself, not as &#x...; entities - the page would be several times larger.
    builder.Services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

    // What AddApplication and AddPersistence need, and nothing of the dashboard host: no client-key
    // authentication, no fallback policy, no background workers. Data Protection keys live in the
    // database (they survive IIS recycles) under this site's own application name.
    builder.Services
        .AddHostCoreInfrastructure(builder.Configuration, "CarWash.Hub.Site")
        .AddApplication()
        .AddPersistence(builder.Configuration);

    builder.Services.AddOptions<SiteHostOptions>().Bind(builder.Configuration.GetSection(SiteHostOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
    builder.Services.AddOptions<SiteRateLimitingOptions>().Bind(builder.Configuration.GetSection(SiteRateLimitingOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
    builder.Services.AddOptions<SiteContactOptions>().Bind(builder.Configuration.GetSection(SiteContactOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();

    builder.Services.AddSingleton<IndexNowNotifier>();
    builder.Services.AddHostedService(services => services.GetRequiredService<IndexNowNotifier>());
    builder.Services.AddHttpClient(IndexNowNotifier.ClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
    builder.Services.AddSingleton<CachedSiteContent>();
    builder.Services.AddSingleton<SiteMediaCache>();
    builder.Services.AddSingleton<PreviewContent>();
    builder.Services.AddSingleton<ContactFormTokens>();

    // The antiforgery cookie: host-only (__Host-), HTTPS-only, never sent cross-site, unreadable by script.
    builder.Services.AddAntiforgery(options =>
    {
        options.Cookie.Name = "__Host-crt-af";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.HttpOnly = true;
        options.SuppressXFrameOptionsHeader = true; // sent by SiteSecurityHeadersMiddleware for every response
    });

    // Pages, robots, the sitemap and llms.txt go out compressed (about 130 KB of HTML becomes ~19 KB);
    // CSS, JavaScript and fonts are already served pre-compressed by MapStaticAssets and are skipped.
    // BREACH needs a secret that repeats in every response next to input the attacker controls.
    // Neither holds here: the antiforgery and timing tokens are encrypted afresh for each response
    // (a random IV every time), and no page echoes anything from the request - the no-JavaScript
    // contact outcome is a whitelisted word mapped to fixed text, and the 404 page does not print the
    // path. SiteTests guards the second point. IIS's own compression stays off (web.config).
    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
        options.Providers.Add<BrotliCompressionProvider>();
        options.Providers.Add<GzipCompressionProvider>();
        options.MimeTypes = [.. ResponseCompressionDefaults.MimeTypes, "text/markdown", "application/manifest+json"];
    });
    // Brotli "Optimal" (about 2 ms a page) beats gzip and Brotli "Fastest" by a third; "SmallestSize" takes 100 times longer.
    builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
    builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);

    // HTTP moves to HTTPS for good (308), so search engines keep only the HTTPS address.
    builder.Services.AddHttpsRedirection(options => options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect);

    builder.Services.AddRazorPages(options =>
    {
        options.Conventions.AddPageRoute("/Index", "en");
        options.Conventions.AddPageRoute("/Preview", "en/preview/{token}");
    });

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            // The sliding window does not say when a permit frees up; its segment length is the honest answer.
            var isContact = context.HttpContext.Request.Path.Value?.EndsWith("/contact", StringComparison.OrdinalIgnoreCase) == true;
            var limits = context.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<SiteRateLimitingOptions>>().CurrentValue;
            var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var reported)
                ? reported
                : isContact ? TimeSpan.FromMinutes(limits.ContactWindowMinutes / 3.0) : TimeSpan.FromSeconds(limits.PageWindowSeconds);
            context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

            // A preview address holds its token; log which kind of page it was, never the token.
            var requestPath = context.HttpContext.Request.Path;
            var loggedPath = requestPath.StartsWithSegments("/preview") || requestPath.StartsWithSegments("/en/preview") ? "/preview/…" : requestPath.Value;
            Log.ForContext("SourceContext", "CarWash.Hub.Site.RateLimiting")
                .Warning("Rate limit reached for {Path} from {Address}", loggedPath, ClientAddress.Of(context.HttpContext));

            if (isContact)
            {
                await ContactEndpoints.WriteTooManyAsync(context.HttpContext, context.HttpContext.RequestServices.GetRequiredService<CachedSiteContent>()).ConfigureAwait(false);
                return;
            }

            context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
            await context.HttpContext.Response.WriteAsync("Too many requests. Please try again shortly.", cancellationToken).ConfigureAwait(false);
        };

        // The contact form: a sliding window per address.
        options.AddPolicy(SiteRateLimitingOptions.ContactPolicy, context =>
        {
            var settings = context.RequestServices.GetRequiredService<IOptionsMonitor<SiteRateLimitingOptions>>().CurrentValue;
            return settings.Enabled
                ? RateLimitPartition.GetSlidingWindowLimiter("contact:" + ClientAddress.Of(context), _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = settings.ContactPermitLimit,
                    Window = TimeSpan.FromMinutes(settings.ContactWindowMinutes),
                    SegmentsPerWindow = 3,
                    QueueLimit = 0,
                    AutoReplenishment = true,
                })
                : RateLimitPartition.GetNoLimiter("contact:off");
        });

        // Everything dynamic: a generous fixed window per address, against floods and scrapers.
        // Static files are left out - a page view loads a dozen of them, and browsers cache them.
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var settings = context.RequestServices.GetRequiredService<IOptionsMonitor<SiteRateLimitingOptions>>().CurrentValue;
            var path = context.Request.Path;
            if (!settings.Enabled || path.StartsWithSegments("/css") || path.StartsWithSegments("/js") || path.StartsWithSegments("/fonts")
                || path.StartsWithSegments("/health") || Path.HasExtension(path.Value) && !path.StartsWithSegments("/media") && !path.StartsWithSegments("/sitemap.xml") && !path.StartsWithSegments("/llms.txt"))
            {
                return RateLimitPartition.GetNoLimiter("static");
            }

            return RateLimitPartition.GetFixedWindowLimiter("page:" + ClientAddress.Of(context), _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = settings.PagePermitLimit,
                Window = TimeSpan.FromSeconds(settings.PageWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true,
            });
        });
    });

    builder.Services.AddHealthChecks()
        .AddSqlServer(
            connectionStringFactory: services => services.GetRequiredService<IConfiguration>().GetConnectionString("Default") ?? string.Empty,
            name: "sqlserver",
            tags: ["ready"]);

    var app = builder.Build();

    // =======================================================================================
    // MIDDLEWARE ORDER IS LOAD-BEARING.
    // =======================================================================================

    // 0. One log line per crawler request (search engines, AI assistants, link previews), with the
    //    final status - so redirects, 404s and rate-limit answers to crawlers are visible too.
    app.UseCrawlerVisitLog();

    // 1. The language comes from the URL, before anything that writes text - the error pages and
    //    the rate limiter's answer included - so all of it is in the page's language.
    app.UseSiteLanguage();

    // 2. Security headers on every response, error pages too.
    app.UseMiddleware<SiteSecurityHeadersMiddleware>();

    // 2b. Compression wraps everything after it, error pages included.
    app.UseResponseCompression();

    // 3. Errors: never a stack trace in production; status codes get the site's own page.
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/error/500");
        app.UseHttpsRedirection();
    }

    app.UseStatusCodePagesWithReExecute("/error/{0}");

    // 4. One address: www.cloudroute-jo.com moves to cloudroute-jo.com for good, and the home page's
    //    other spellings (/Index, /en/, /EN) move to / and /en.
    app.UseRewriter(new RewriteOptions().AddRedirectToNonWwwPermanent().Add(new SiteCanonicalPathRule()));

    app.UseRouting();
    app.UseRateLimiter();
    app.UseAntiforgery();

    app.MapStaticAssets();
    app.MapRazorPages().WithStaticAssets();
    app.MapContactForm();
    app.MapSiteEndpoints();
    app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

    await app.RunAsync().ConfigureAwait(false);
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "The public site failed to start");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync().ConfigureAwait(false);
}

/// <summary>The public site's entry point.</summary>
/// <remarks>Layer: Site. Partial and public so integration tests can host it.</remarks>
public partial class Program
{
}
