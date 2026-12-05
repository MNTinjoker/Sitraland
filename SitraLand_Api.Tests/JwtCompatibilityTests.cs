using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SitraLand_Api;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class JwtCompatibilityTests
{
    private const string SigningKey = "sitraland-test-signing-key-32-bytes-minimum";

    [Fact]
    public void NewTokens_ContainConfiguredIssuerAndAudience()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:lifetime"] = "7",
                ["Jwt:Issuer"] = "https://issuer.example.test",
                ["Jwt:Audience"] = "https://api.example.test"
            })
            .Build();

        var service = new AuthService(null!, configuration);
        var credentials = CreateSigningCredentials();
        var token = Assert.IsType<JwtSecurityToken>(
            service.GenerateTokenOptions(credentials, [new Claim(ClaimTypes.Name, "test-user")]));

        Assert.Equal("https://issuer.example.test", token.Issuer);
        Assert.Contains("https://api.example.test", token.Audiences);
        Assert.True(token.ValidTo > DateTime.UtcNow.AddDays(6));
    }

    [Fact]
    public void NewTokens_UseSitralandDefaultsWhenIssuerAndAudienceAreNotConfigured()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:lifetime"] = "7"
            })
            .Build();

        var service = new AuthService(null!, configuration);
        var token = Assert.IsType<JwtSecurityToken>(
            service.GenerateTokenOptions(CreateSigningCredentials(), []));

        Assert.Equal(AuthService.DefaultIssuer, token.Issuer);
        Assert.Contains(AuthService.DefaultAudience, token.Audiences);
    }

    [Fact]
    public void PhaseOneValidation_AcceptsUnexpiredLegacyTokenWithoutIssuerOrAudience()
    {
        var legacyToken = new JwtSecurityToken(
            claims: [new Claim(ClaimTypes.Name, "legacy-user")],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: CreateSigningCredentials());

        var serializedToken = new JwtSecurityTokenHandler().WriteToken(legacyToken);
        var validationParameters = ServiceExtensions.CreateTokenValidationParameters(SigningKey);

        Assert.False(validationParameters.ValidateIssuer);
        Assert.False(validationParameters.ValidateAudience);
        Assert.True(validationParameters.ValidateLifetime);
        Assert.True(validationParameters.ValidateIssuerSigningKey);

        var principal = new JwtSecurityTokenHandler().ValidateToken(
            serializedToken,
            validationParameters,
            out _);

        Assert.True(principal.Identity?.IsAuthenticated);
        Assert.Equal("legacy-user", principal.Identity?.Name);
    }

    [Fact]
    public void TokenValidation_RejectsAnUntrustedIssuer()
    {
        var token = new JwtSecurityToken(
            issuer: "https://attacker.example.test",
            audience: "https://api.example.test",
            claims: [new Claim(ClaimTypes.Name, "test-user")],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: CreateSigningCredentials());
        var serializedToken = new JwtSecurityTokenHandler().WriteToken(token);
        var parameters = ServiceExtensions.CreateTokenValidationParameters(
            SigningKey, "https://issuer.example.test", "https://api.example.test");

        Assert.Throws<SecurityTokenInvalidIssuerException>(() =>
            new JwtSecurityTokenHandler().ValidateToken(serializedToken, parameters, out _));
    }

    [Fact]
    public void TokenValidation_RejectsAnUntrustedAudience()
    {
        var token = new JwtSecurityToken(
            issuer: "https://issuer.example.test",
            audience: "https://attacker.example.test",
            claims: [new Claim(ClaimTypes.Name, "test-user")],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: CreateSigningCredentials());
        var serializedToken = new JwtSecurityTokenHandler().WriteToken(token);
        var parameters = ServiceExtensions.CreateTokenValidationParameters(
            SigningKey, "https://issuer.example.test", "https://api.example.test");

        Assert.Throws<SecurityTokenInvalidAudienceException>(() =>
            new JwtSecurityTokenHandler().ValidateToken(serializedToken, parameters, out _));
    }

    [Fact]
    public void TokenValidation_AcceptsTheConfiguredIssuerAndAudience()
    {
        var token = new JwtSecurityToken(
            issuer: "https://issuer.example.test",
            audience: "https://api.example.test",
            claims: [new Claim(ClaimTypes.Name, "test-user")],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: CreateSigningCredentials());
        var serializedToken = new JwtSecurityTokenHandler().WriteToken(token);
        var parameters = ServiceExtensions.CreateTokenValidationParameters(
            SigningKey, "https://issuer.example.test", "https://api.example.test");

        var principal = new JwtSecurityTokenHandler().ValidateToken(serializedToken, parameters, out _);

        Assert.True(principal.Identity?.IsAuthenticated);
        Assert.Equal("test-user", principal.Identity?.Name);
    }

    private static SigningCredentials CreateSigningCredentials()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
        return new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }
}
