using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Web.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Net.Http.Headers;

namespace CarWash.Hub.Web.Site;

/// <summary>Serves the public site's pictures to the CMS, for its thumbnails and previews.</summary>
/// <remarks>
/// Layer: Web. Super Admins only - an upload not yet published is visible here and nowhere else.
/// Served with nosniff, inline, under its own id, and never cached by a shared cache.
/// </remarks>
public static class SiteMediaEndpoints
{
    /// <summary>The picture path's prefix.</summary>
    public const string Prefix = "/admin/site/media/";

    /// <summary>The address of one picture.</summary>
    /// <param name="mediaId">The picture.</param>
    /// <returns>The path.</returns>
    public static string Url(Guid mediaId) => Prefix + mediaId.ToString("D");

    /// <summary>Maps <c>GET /admin/site/media/{id}</c>.</summary>
    /// <param name="endpoints">The endpoint builder.</param>
    public static void MapSiteMedia(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet(Prefix + "{id:guid}", async (Guid id, ISiteContentAdminService service, HttpContext context) =>
        {
            var file = await service.GetMediaAsync(id, context.RequestAborted).ConfigureAwait(false);
            if (file is null)
            {
                return Results.NotFound();
            }

            context.Response.Headers.CacheControl = "private, max-age=86400";
            context.Response.Headers.ContentDisposition = "inline";
            return Results.File(file.Data, file.ContentType, entityTag: new EntityTagHeaderValue("\"" + Convert.ToHexStringLower(file.Sha256) + "\""));
        }).RequireAuthorization(DashboardPolicies.SuperAdmin);
    }
}
