using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Application.Features.Site.Rendering;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using AppValidationException = CarWash.Hub.Application.Exceptions.ValidationException;

namespace CarWash.Hub.Site.Hosting;

/// <summary>The contact form as posted.</summary>
/// <remarks>Layer: Site. Read from the form by hand, after the antiforgery check.</remarks>
public sealed class ContactForm
{
    /// <summary>Gets or sets the sender's name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the phone number.</summary>
    public string? Phone { get; set; }

    /// <summary>Gets or sets the chosen topic's id.</summary>
    public string? Topic { get; set; }

    /// <summary>Gets or sets the message.</summary>
    public string? Message { get; set; }

    /// <summary>Gets or sets the honeypot: hidden from people, filled in by scripts.</summary>
    public string? Website { get; set; }

    /// <summary>Gets or sets the signed time the form was served (the form field <c>ts</c>).</summary>
    public string? Ts { get; set; }
}

/// <summary>Receives the contact form.</summary>
/// <remarks>
/// Layer: Site.
/// <para>
/// Layers of protection, outermost first: the per-address rate limit (in memory), the antiforgery
/// token (the framework checks it for any form-bound endpoint), a size limit, a honeypot field, the
/// signed timing token, validation, and the daily caps per phone and address (in the database).
/// A honeypot or too-fast submission is told it succeeded and stored nowhere, so a script learns
/// nothing.
/// </para>
/// <para>
/// The page posts with <c>fetch</c> and gets JSON; without JavaScript the form posts normally and the
/// answer is a redirect back to a fixed address - never one taken from the request.
/// </para>
/// </remarks>
public static class ContactEndpoints
{
    private const int MaxBodyBytes = 16 * 1024;

    /// <summary>Maps <c>POST /contact</c> and <c>POST /en/contact</c>.</summary>
    /// <param name="app">The endpoint builder.</param>
    /// <returns>The endpoint builder.</returns>
    public static IEndpointRouteBuilder MapContactForm(this IEndpointRouteBuilder app)
    {
        foreach (var pattern in new[] { "/contact", "/en/contact" })
        {
            app.MapPost(pattern, SubmitAsync)
                .RequireRateLimiting(SiteRateLimitingOptions.ContactPolicy)
                .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes))

                // The handler validates the antiforgery token itself, first thing, so a missing or
                // stale token gets a clear 400 in the page's language instead of a binding failure.
                .DisableAntiforgery();
        }

        return app;
    }

    /// <summary>Whether the caller wants JSON (the page's script) rather than a redirect.</summary>
    /// <param name="request">The request.</param>
    /// <returns>True for the script.</returns>
    public static bool WantsJson(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Headers.Accept.Any(value => value?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true);
    }

    /// <summary>The answer when the rate limit refuses a submission.</summary>
    /// <param name="context">The request.</param>
    /// <param name="content">The live content, for the wording.</param>
    /// <returns>A task that completes when written.</returns>
    public static async Task WriteTooManyAsync(HttpContext context, CachedSiteContent content)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(content);

        var page = await PageAsync(context, content).ConfigureAwait(false);
        var text = page.T("contact.tooMany");
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        if (WantsJson(context.Request))
        {
            await context.Response.WriteAsJsonAsync(new ContactResponse(false, text, null)).ConfigureAwait(false);
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        var home = SiteLanguage.Prefix(page.Lang) + "/#contact";
        await context.Response.WriteAsync(
            $"<!DOCTYPE html><html lang=\"{page.Lang}\" dir=\"{page.Dir}\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>429</title>" +
            $"<body style=\"margin:0;background:#071628;color:#F2F6F9;font:17px/1.7 sans-serif;padding:48px 24px\"><p>{System.Net.WebUtility.HtmlEncode(text)}</p>" +
            $"<p><a style=\"color:#2EA8E6\" href=\"{home}\">{System.Net.WebUtility.HtmlEncode(page.T("common.backHome"))}</a></p></body></html>").ConfigureAwait(false);
    }

    private static async Task<SitePageView> PageAsync(HttpContext context, CachedSiteContent content)
    {
        var language = SiteLanguage.Of(context);
        var current = await content.GetAsync(context.RequestAborted).ConfigureAwait(false);
        var snapshot = current?.Snapshot ?? SiteSnapshotFactory.Create(null, [], [], [], [], [], [], new Dictionary<Guid, SiteMediaInfo>());
        return new SitePageView(snapshot, language, id => string.Empty);
    }

    private static async Task<IResult> SubmitAsync(
        HttpContext context,
        CachedSiteContent content,
        ContactFormTokens tokens,
        IContactRequestService service,
        IAntiforgery antiforgery,
        ILoggerFactory loggerFactory)
    {
        var page = await PageAsync(context, content).ConfigureAwait(false);
        var json = WantsJson(context.Request);

        IResult Answer(int status, string outcome, string message, IReadOnlyDictionary<string, string[]>? errors = null)
        {
            if (json)
            {
                return Results.Json(new ContactResponse(status < 300, message, errors), statusCode: status);
            }

            // A fixed address in the page's language; nothing from the request goes into it.
            context.Response.Headers.Location = SiteLanguage.Prefix(page.Lang) + "/?contact=" + outcome + "#contact";
            return Results.StatusCode(StatusCodes.Status303SeeOther);
        }

        if (!context.Request.HasFormContentType)
        {
            return Answer(StatusCodes.Status400BadRequest, "failed", page.T("contact.failed"));
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context).ConfigureAwait(false);
        }
        catch (AntiforgeryValidationException)
        {
            return Answer(StatusCodes.Status400BadRequest, "expired", page.T("contact.expired"));
        }

        var fields = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
        var form = new ContactForm
        {
            Name = fields["name"],
            Phone = fields["phone"],
            Topic = fields["topic"],
            Message = fields["message"],
            Website = fields["website"],
            Ts = fields["ts"],
        };

        // A script filled in the hidden field, or answered faster than anyone can type: thank it and
        // store nothing.
        var timing = tokens.Check(form.Ts);
        if (!string.IsNullOrEmpty(form.Website) || timing == ContactTimingCheck.TooFast)
        {
            loggerFactory.CreateLogger(typeof(ContactEndpoints)).LogInformation("Contact form submission dropped as automated ({Reason})", string.IsNullOrEmpty(form.Website) ? "too fast" : "honeypot");
            return Answer(StatusCodes.Status200OK, "sent", page.T("contact.sent"));
        }

        if (timing == ContactTimingCheck.Expired)
        {
            return Answer(StatusCodes.Status400BadRequest, "expired", page.T("contact.expired"));
        }

        var topic = Guid.TryParse(form.Topic, out var topicId) ? page.List("contact.topics").FirstOrDefault(item => item.Id == topicId) : null;

        try
        {
            var outcome = await service.SubmitAsync(
                new SubmitContactRequest
                {
                    Name = form.Name ?? string.Empty,
                    Phone = form.Phone ?? string.Empty,
                    Topic = topic?.Title ?? string.Empty,
                    Message = form.Message,
                    Language = page.Lang,
                    IpAddress = ClientAddress.Of(context),
                    UserAgent = context.Request.Headers.UserAgent.ToString(),
                },
                context.RequestAborted).ConfigureAwait(false);

            return outcome == ContactSubmitOutcome.Accepted
                ? Answer(StatusCodes.Status200OK, "sent", page.T("contact.sent"))
                : Answer(StatusCodes.Status429TooManyRequests, "limit", page.T("contact.tooMany"));
        }
        catch (AppValidationException exception)
        {
            var errors = exception.Errors.ToDictionary(pair => pair.Key.ToLowerInvariant(), pair => pair.Value, StringComparer.Ordinal);
            return Answer(StatusCodes.Status400BadRequest, "invalid", page.T("contact.failed"), errors);
        }
    }

    /// <summary>What the page's script receives.</summary>
    /// <param name="Ok">Whether the message was taken.</param>
    /// <param name="Message">The wording to show.</param>
    /// <param name="Errors">Messages per field, when invalid.</param>
    public sealed record ContactResponse(bool Ok, string Message, IReadOnlyDictionary<string, string[]>? Errors);
}
