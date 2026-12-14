using System.Security.Cryptography;
using System.Text;

namespace SPDAgent.Web.Services;

/// <summary>
/// 本地开发用账号库。账号与口令由 DemoAccount 配置段注入，
/// 生产环境必须替换为院内统一身份认证。
/// </summary>
public sealed class DemoAccountStore
{
    private readonly DemoAccount[] _accounts;

    public DemoAccountStore(IConfiguration configuration, IWebHostEnvironment environment)
    {
        Enabled = environment.IsDevelopment();
        _accounts = configuration.GetSection("DemoAccount").Get<DemoAccount[]>() ?? [];
        _accounts = _accounts
            .Where(item => !string.IsNullOrWhiteSpace(item.Username)
                && !string.IsNullOrEmpty(item.Password)
                && !string.IsNullOrWhiteSpace(item.DisplayName))
            .ToArray();

        Enabled &= _accounts.Length > 0;
    }

    public bool Enabled { get; }

    public IReadOnlyList<DemoAccountOption> Shortcuts => Enabled
        ? _accounts
            .Select(item => new DemoAccountOption(item.Username, item.DisplayName, item.Role, item.Scope))
            .ToList()
        : [];

    public DemoAccount? Authenticate(string? username, string? password)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return null;
        }

        var account = _accounts.FirstOrDefault(item =>
            string.Equals(item.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));
        if (account is null)
        {
            return null;
        }

        var expected = Encoding.UTF8.GetBytes(account.Password);
        var actual = Encoding.UTF8.GetBytes(password);
        return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual)
            ? account
            : null;
    }
}