using System.Reflection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using SPDAgent.Contracts;
using SPDAgentTest.Data;
using SPDAgentTest.Services;

var builder = WebApplication.CreateBuilder(args);

// Visual Studio / 命令行可能绕过 Development 启动配置。仅在必需配置缺失时读取 User Secrets，
// 随后重新叠加环境变量与命令行，避免本地密钥覆盖显式部署配置。
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("SPDDb")) ||
    string.IsNullOrWhiteSpace(builder.Configuration["InternalApi:Key"]))
{
    builder.Configuration
        .AddUserSecrets<Program>(optional: true)
        .AddEnvironmentVariables()
        .AddCommandLine(args);
}

#if DEBUG
{
    var userSecretsId = typeof(Program).Assembly.GetCustomAttributesData()
        .FirstOrDefault(attribute => attribute.AttributeType.Name == "UserSecretsIdAttribute")?
        .ConstructorArguments.FirstOrDefault().Value as string;
    var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    var secretsFile = string.IsNullOrWhiteSpace(userSecretsId)
        ? string.Empty
        : Path.Combine(appDataPath, "Microsoft", "UserSecrets", userSecretsId, "secrets.json");
    var environmentNames = new[]
    {
        "APPDATA", "USERPROFILE", "DOTNET_USER_SECRETS_HOME", "ASPNETCORE_ENVIRONMENT",
        "DOTNET_ENVIRONMENT", "ConnectionStrings__SPDDb", "InternalApi__Key"
    };
    var diagnostics = new System.Text.StringBuilder();
    diagnostics.AppendLine($"Environment: {builder.Environment.EnvironmentName}");
    diagnostics.AppendLine($"User: {Environment.UserDomainName}\\{Environment.UserName}");
    diagnostics.AppendLine($"AppData: {appDataPath}");
    diagnostics.AppendLine($"UserSecretsId: {userSecretsId ?? "<missing>"}");
    diagnostics.AppendLine($"SecretsFile: {secretsFile}");
    diagnostics.AppendLine($"SecretsFileExists: {(!string.IsNullOrWhiteSpace(secretsFile) && File.Exists(secretsFile))}");
    diagnostics.AppendLine($"HasConnectionString: {!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("SPDDb"))}");
    diagnostics.AppendLine($"HasInternalApiKey: {!string.IsNullOrWhiteSpace(builder.Configuration["InternalApi:Key"])}");
    foreach (var name in environmentNames)
    {
        var value = Environment.GetEnvironmentVariable(name);
        diagnostics.AppendLine($"Env {name}: present={value is not null}, length={value?.Length ?? 0}");
    }
    diagnostics.AppendLine("Providers:");
    foreach (var provider in ((IConfigurationRoot)builder.Configuration).Providers)
    {
        diagnostics.AppendLine($"  {provider.GetType().FullName}");
    }
    File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "startup-diagnostic.txt"), diagnostics.ToString());
}
#endif

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SPDAgent SPD API",
        Version = "v1",
        Description = "院内 SPD 耗材、库存、预警与供应商聚合接口。"
    });

    options.AddSecurityDefinition(InternalApiKeyAuthenticationHandler.SchemeName, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = InternalApiKeyAuthenticationHandler.HeaderName,
        Description = "院内服务间调用密钥，由 User Secrets 或环境变量 InternalApi:Key 提供。"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = InternalApiKeyAuthenticationHandler.SchemeName
            }
        }] = Array.Empty<string>()
    });

    var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var connectionString = builder.Configuration.GetConnectionString("SPDDb");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "未配置数据库连接字符串。请通过 User Secrets 或环境变量 ConnectionStrings:SPDDb 提供配置。");
}

var internalApiKey = builder.Configuration["InternalApi:Key"];
if (string.IsNullOrWhiteSpace(internalApiKey))
{
    throw new InvalidOperationException(
        "未配置 InternalApi:Key。请通过 User Secrets 或环境变量提供内部 API 密钥，禁止在仓库中保存明文密钥。");
}

builder.Services.AddDbContext<SPDDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 0))));
builder.Services.AddScoped<ISpdDataQueryService, SpdDataQueryService>();
builder.Services.AddScoped<DemoDataSeeder>();

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = InternalApiKeyAuthenticationHandler.SchemeName;
        options.DefaultChallengeScheme = InternalApiKeyAuthenticationHandler.SchemeName;
    })
    .AddScheme<AuthenticationSchemeOptions, InternalApiKeyAuthenticationHandler>(
        InternalApiKeyAuthenticationHandler.SchemeName,
        _ => { });
builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment()
    && builder.Configuration.GetValue<bool>("DemoData:Enabled"))
{
    try
    {
        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();
        await seeder.SeedAsync();
    }
    catch (Exception exception)
    {
        app.Logger.LogWarning(
            "演示数据初始化失败（{ExceptionType}），API 将继续启动。",
            exception.GetType().Name);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", async (ISpdDataQueryService data, CancellationToken cancellationToken) =>
{
    try
    {
        var databaseAvailable = await data.CanConnectAsync(cancellationToken);
        var response = new HealthResponse(
            Status: databaseAvailable ? "healthy" : "degraded",
            Service: "SPDAgentTest",
            DatabaseAvailable: databaseAvailable,
            CheckedAt: DateTimeOffset.Now,
            Message: databaseAvailable ? "数据库连接正常。" : "数据库当前不可用。");
        return databaseAvailable ? Results.Ok(response) : Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception)
    {
        var response = new HealthResponse(
            Status: "unhealthy",
            Service: "SPDAgentTest",
            DatabaseAvailable: false,
            CheckedAt: DateTimeOffset.Now,
            Message: "健康检查执行失败。");
        return Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();

app.MapGet("/api/health", async (ISpdDataQueryService data, CancellationToken cancellationToken) =>
{
    try
    {
        var databaseAvailable = await data.CanConnectAsync(cancellationToken);
        var response = new HealthResponse(
            Status: databaseAvailable ? "healthy" : "degraded",
            Service: "SPDAgentTest",
            DatabaseAvailable: databaseAvailable,
            CheckedAt: DateTimeOffset.Now,
            Message: databaseAvailable ? "数据库连接正常。" : "数据库当前不可用。");
        return databaseAvailable ? Results.Ok(response) : Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception)
    {
        return Results.Json(
            new HealthResponse("unhealthy", "SPDAgentTest", false, DateTimeOffset.Now, "健康检查执行失败。"),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();

app.Run();
