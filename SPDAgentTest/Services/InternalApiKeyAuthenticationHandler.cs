using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace SPDAgentTest.Services;

/// <summary>供院内 Web 服务调用 API 的轻量内部密钥认证。</summary>
public sealed class InternalApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "InternalApiKey";
    public const string HeaderName = "X-Internal-Api-Key";

    private readonly IConfiguration _configuration;

    public InternalApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration)
        : base(options, logger, encoder)
    {
        _configuration = configuration;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var headerValue)
            || string.IsNullOrWhiteSpace(headerValue))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var expectedKey = _configuration["InternalApi:Key"];
        if (string.IsNullOrWhiteSpace(expectedKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("服务端未配置内部 API 密钥。"));
        }

        var provided = Encoding.UTF8.GetBytes(headerValue.ToString());
        var expected = Encoding.UTF8.GetBytes(expectedKey);
        if (provided.Length != expected.Length || !CryptographicOperations.FixedTimeEquals(provided, expected))
        {
            return Task.FromResult(AuthenticateResult.Fail("内部 API 密钥无效。"));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "spd-web"),
            new Claim(ClaimTypes.Name, "SPD Web"),
            new Claim(ClaimTypes.Role, "InternalService")
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}