using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using TenderAlert.API.Auth;
using TenderAlert.Domain.Entities;
using Xunit;

namespace TenderAlert.Tests;

public class AuthTests
{
    private static IConfiguration Config() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "test-signing-key-at-least-32-chars-long-000",
            ["Jwt:Issuer"] = "tenderalert",
            ["Jwt:Audience"] = "tenderalert-app",
            ["Jwt:ExpiryMinutes"] = "60",
        })
        .Build();

    [Fact]
    public void Jwt_carries_user_id_email_and_role()
    {
        var svc = new JwtTokenService(Config());
        var user = new User { Email = "owner@test.com", Role = UserRole.Admin };

        var (token, expires) = svc.Create(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(user.Id.ToString(), jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("owner@test.com", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Admin", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.True(expires > DateTime.UtcNow);
    }

    [Fact]
    public void Jwt_is_signed_with_configured_issuer_and_audience()
    {
        var svc = new JwtTokenService(Config());
        var (token, _) = svc.Create(new User { Email = "u@test.com" });
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("tenderalert", jwt.Issuer);
        Assert.Contains("tenderalert-app", jwt.Audiences);
    }

    [Fact]
    public void Password_hash_roundtrips_and_rejects_wrong_password()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("correct horse battery");

        Assert.NotEqual("correct horse battery", hash);            // never stored in plaintext
        Assert.True(BCrypt.Net.BCrypt.Verify("correct horse battery", hash));
        Assert.False(BCrypt.Net.BCrypt.Verify("wrong password", hash));
    }
}
