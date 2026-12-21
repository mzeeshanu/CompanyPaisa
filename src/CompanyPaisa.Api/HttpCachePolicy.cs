using CompanyPaisa.Api.Options;

namespace CompanyPaisa.Api;

/// <summary>
/// Single place for HTTP <c>Cache-Control</c> rules across pages, sitemaps, hashed static assets, and private endpoints.
/// </summary>
public static class HttpCachePolicy
{
    /// <summary>Private or session-issuing endpoints (<c>/api/session</c>, <c>/ops/*</c>): never stored by browsers or proxies.</summary>
    public const string NoStore = "no-store";

    /// <summary>Content-hashed Vite assets under <c>/assets/*</c>: immutable for a year.</summary>
    public const string ImmutableAsset = "public, max-age=31536000, immutable";

    /// <summary>Sitemap index and sitemap files: cached for a day.</summary>
    public const string Sitemap = "public, max-age=86400";

    /// <summary>
    /// Server-rendered HTML pages. Pages are identical for every visitor and set no cookie, so Cloudflare keeps them for
    /// <see cref="HostingOptions.PageEdgeCacheSeconds"/> and browsers briefly. A 404 page is kept at most an hour on the
    /// edge (and 60s in browsers) so new companies appear promptly after a data refresh.
    /// </summary>
    public static string Page(HostingOptions hosting, bool found)
    {
        var edge = found ? hosting.PageEdgeCacheSeconds : Math.Min(hosting.PageEdgeCacheSeconds, 3600);
        var browser = Math.Min(hosting.PageBrowserCacheSeconds, found ? edge : Math.Min(edge, 60));
        return edge == 0 ? "no-cache" : $"public, max-age={browser}, s-maxage={edge}";
    }
}
