namespace CarWash.Hub.Site.Hosting;

/// <summary>The public site's security headers.</summary>
/// <remarks>
/// Layer: Site.
/// <para>
/// <b>Scripts only from this origin, never inline.</b> The page's only script is <c>/js/site.js</c>;
/// no inline executable script and no inline event handler exist, so an injected one cannot run.
/// The one inline <c>&lt;script&gt;</c> is the JSON-LD block (<c>type="application/ld+json"</c>):
/// data that browsers never execute, so the policy does not apply to it. Inline styles
/// are allowed, as in the dashboard: the design is built on style attributes, and styles cannot run
/// code. Fonts, pictures and everything else come from this origin too - the site makes no
/// third-party request at all.
/// </para>
/// <para>
/// <b>HSTS without includeSubDomains.</b> This is the apex domain: including subdomains would force
/// HTTPS on every <c>*.cloudroute-jo.com</c>, present and future, for a year.
/// </para>
/// <para>
/// A preview page also gets <c>no-store</c>, <c>noindex</c> and no Referer, because its address
/// holds the preview token.
/// </para>
/// </remarks>
/// <param name="next">The next middleware.</param>
/// <param name="environment">The hosting environment.</param>
public sealed class SiteSecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    /// <summary>The page's content security policy.</summary>
    public const string ContentSecurityPolicy =
        "default-src 'self'; base-uri 'self'; object-src 'none'; frame-ancestors 'none'; form-action 'self'; " +
        "script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; " +
        "manifest-src 'self'; media-src 'none'; worker-src 'none'; upgrade-insecure-requests";

    /// <summary>The HSTS policy: one year, this host only.</summary>
    public const string StrictTransportSecurity = "max-age=31536000";

    /// <summary>Processes a request.</summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task that completes when the request has been handled.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var isPreview = context.Request.Path.StartsWithSegments("/preview") || context.Request.Path.StartsWithSegments("/en/preview");
        var strictTransport = context.Request.IsHttps && !environment.IsDevelopment();

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Content-Security-Policy"] = ContentSecurityPolicy;
            headers["Referrer-Policy"] = isPreview ? "no-referrer" : "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-site";

            if (strictTransport)
            {
                headers["Strict-Transport-Security"] = StrictTransportSecurity;
            }

            var isHtml = context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;
            if (isPreview)
            {
                headers.CacheControl = "no-store";
                headers["X-Robots-Tag"] = "noindex, nofollow";
            }
            else if (isHtml)
            {
                // Each page carries the visitor's own antiforgery token: never shared caches.
                headers.CacheControl = "no-cache, private";
            }

            headers.Remove("Server");
            headers.Remove("X-Powered-By");
            return Task.CompletedTask;
        });

        return next(context);
    }
}
