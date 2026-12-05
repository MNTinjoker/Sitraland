using Microsoft.AspNetCore.Http;

namespace SitraLand_Api.Tests;

public class SecurityConfigurationTests
{
    [Fact]
    public void BuildAllowedOrigins_ProductionAllowsOnlyHttpsConfiguredOrigins()
    {
        var origins = SecurityConfiguration.BuildAllowedOrigins(
        [
            "https://admin.example.test",
            "http://legacy.example.test",
            "http://localhost:4200"
        ],
        isDevelopment: false);

        Assert.Contains("https://www.sitraland.com", origins);
        Assert.Contains("https://sitraland.com", origins);
        Assert.Contains("https://admin.example.test", origins);
        Assert.DoesNotContain("http://legacy.example.test", origins);
        Assert.DoesNotContain("http://localhost:4200", origins);
    }

    [Fact]
    public void BuildAllowedOrigins_DevelopmentAllowsLocalhostHttpButNotPublicHttp()
    {
        var origins = SecurityConfiguration.BuildAllowedOrigins(
        [
            "http://localhost:4300",
            "http://staging.example.test"
        ],
        isDevelopment: true);

        Assert.Contains("http://localhost:4200", origins);
        Assert.Contains("https://localhost:4200", origins);
        Assert.Contains("http://localhost:4300", origins);
        Assert.DoesNotContain("http://staging.example.test", origins);
    }

    [Fact]
    public void BuildAllowedOrigins_RejectsOriginsContainingPathsOrCredentials()
    {
        var origins = SecurityConfiguration.BuildAllowedOrigins(
        [
            "https://example.test/admin",
            "https://user:password@example.test"
        ],
        isDevelopment: false);

        Assert.DoesNotContain("https://example.test", origins);
    }

    [Fact]
    public void ApplySecurityHeaders_SetsBrowserHardeningHeaders()
    {
        var headers = new HeaderDictionary();

        SecurityConfiguration.ApplySecurityHeaders(headers);

        Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
        Assert.Equal("DENY", headers["X-Frame-Options"]);
        Assert.Equal("strict-origin-when-cross-origin", headers["Referrer-Policy"]);
        Assert.Equal("camera=(), microphone=(), geolocation=()", headers["Permissions-Policy"]);
    }
}
