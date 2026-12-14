using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using SPDAgent.Web.Components;
using SPDAgent.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// 登录态保存在 HttpOnly Cookie 中，配合 Blazor 授权组件实现路由级访问控制。
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "spd.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.LoginPath = "/login";
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5161";
builder.Services.AddHttpClient<ISpdDataService, HttpSpdDataService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(10);
});

// 演示账号仅从配置读取；生产环境不会启用演示登录。
builder.Services.AddSingleton<DemoAccountStore>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/api/auth/login", async (
    LoginRequest request,
    HttpContext httpContext,
    DemoAccountStore accounts) =>
{
    if (!accounts.Enabled)
    {
        return Results.Json(
            new { ok = false, message = "当前环境未启用账号登录，请接入院内统一身份认证。" },
            statusCode: StatusCodes.Status401Unauthorized);
    }

    var account = accounts.Authenticate(request.Username, request.Password);
    if (account is null)
    {
        return Results.Json(
            new { ok = false, message = "工号或密码不正确，请重新输入。" },
            statusCode: StatusCodes.Status401Unauthorized);
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, account.Username),
        new(ClaimTypes.Name, account.DisplayName),
        new(ClaimTypes.Role, account.Role),
        new("spd:department", account.Department),
        new("spd:hospital", account.Hospital),
        new("spd:scope", account.Scope)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties
        {
            IsPersistent = false,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        });

    return Results.Json(new
    {
        ok = true,
        user = new
        {
            account.Username,
            account.DisplayName,
            account.Role,
            account.Department,
            account.Hospital
        }
    });
});

app.MapPost("/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();