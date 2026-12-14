namespace SPDAgent.Web.Services;

/// <summary>登录请求。</summary>
public record LoginRequest(string Username, string Password, bool RememberMe);

/// <summary>从配置读取的演示账号定义。仅用于本地开发环境。</summary>
public record DemoAccount(
    string Username,
    string Password,
    string DisplayName,
    string Role,
    string Department,
    string Hospital,
    string Scope);

/// <summary>登录页可展示的演示账号信息，不包含口令。</summary>
public record DemoAccountOption(
    string Username,
    string DisplayName,
    string Role,
    string Scope);

/// <summary>登录用户信息。</summary>
public record SpdUserInfo(
    string Username,
    string DisplayName,
    string Role,
    string Department,
    string Hospital);

/// <summary>浏览器端登录结果（与 wwwroot/js/spd.js 的返回结构对应）。</summary>
public record LoginResponse(bool Ok, string? Message, SpdUserInfo? User);