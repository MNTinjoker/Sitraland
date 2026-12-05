using Microsoft.AspNetCore.Http;

namespace SitraLand_Api;

public static class SecurityConfiguration
{
    private static readonly string[] ProductionOrigins =
    [
        "https://www.sitraland.com",
        "https://sitraland.com"
    ];

    public static string[] BuildAllowedOrigins(IEnumerable<string>? configuredOrigins, bool isDevelopment)
    {
        var allowed = new HashSet<string>(ProductionOrigins, StringComparer.OrdinalIgnoreCase);

        if (isDevelopment)
        {
            allowed.Add("http://localhost:4200");
            allowed.Add("https://localhost:4200");
        }

        if (configuredOrigins == null)
            return allowed.ToArray();

        foreach (var configuredOrigin in configuredOrigins)
        {
            if (string.IsNullOrWhiteSpace(configuredOrigin) ||
                !Uri.TryCreate(configuredOrigin.Trim(), UriKind.Absolute, out var uri) ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                uri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment))
            {
                continue;
            }

            var isHttps = string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
            var isDevelopmentLoopback = isDevelopment &&
                uri.IsLoopback &&
                string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);

            if (isHttps || isDevelopmentLoopback)
                allowed.Add(uri.GetLeftPart(UriPartial.Authority));
        }

        return allowed.ToArray();
    }

    public static void ApplySecurityHeaders(IHeaderDictionary headers)
    {
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    }
}
