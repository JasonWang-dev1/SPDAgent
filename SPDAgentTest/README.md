# SPDAgent

SPDAgent 是一个前后端分离的院内 SPD 耗材供应链演示系统。Web 端通过内部 API 调用后端，后端使用 EF Core 从 MySQL 聚合耗材、库存、预警、供应商和出入库事件数据；页面不再回退到本地仿真数据。

## 解决方案结构

```text
SPDAgent/
├─ SPDAgent.Contracts/   前后端共享 DTO、查询条件与枚举
├─ SPDAgentTest/         ASP.NET Core Web API、EF Core、MySQL 数据访问
├─ SPDAgent.Web/         Blazor Interactive Server Web 应用
└─ SPDAgent.sln          解决方案文件
```

职责边界：

- `SPDAgent.Contracts`：只放共享契约，不依赖数据库或 Web 框架。
- `SPDAgentTest`：负责认证、业务查询、聚合和数据库写入，不承担页面展示。
- `SPDAgent.Web`：负责登录态、页面展示和 API 调用，不直接访问数据库。

## 技术栈

- .NET 8
- ASP.NET Core Web API
- Blazor Interactive Server
- Entity Framework Core 8 + Pomelo MySQL Provider
- Cookie Authentication + 内部 API Key 认证
- Swagger / OpenAPI（仅 Development）

## 本地端口

| 服务 | HTTP 地址 |
| --- | --- |
| API | `http://localhost:5161` |
| Swagger | `http://localhost:5161/swagger` |
| Web | `http://localhost:5048` |

## 环境要求

- .NET 8 SDK
- MySQL 8.x
- 已创建目标数据库并导入项目对应的数据表
- 可访问数据库的网络环境

项目不会在启动时自动建库或执行迁移。

## 必需配置

### API

API 启动前需要以下两个配置项：

- `ConnectionStrings:SPDDb`：MySQL 连接字符串。
- `InternalApi:Key`：Web 调用 API 时使用的服务间密钥。

推荐使用 .NET User Secrets：

```powershell
dotnet user-secrets --project .\SPDAgentTest set "ConnectionStrings:SPDDb" "<由数据库管理员提供>"
dotnet user-secrets --project .\SPDAgentTest set "InternalApi:Key" "<随机生成的内部服务密钥>"
```

也可通过环境变量提供：

```powershell
$env:ConnectionStrings__SPDDb = "<由数据库管理员提供>"
$env:InternalApi__Key = "<随机生成的内部服务密钥>"
```

### Web

Web 需要与 API 相同的内部服务密钥：

```powershell
dotnet user-secrets --project .\SPDAgent.Web set "InternalApi:Key" "<与 API 相同的内部服务密钥>"
```

API 地址由 `SPDAgent.Web/appsettings.json` 中的 `Api:BaseUrl` 指定，也可用环境变量 `Api__BaseUrl` 覆盖。

### 开发演示账号

演示账号仅在 `Development` 环境启用，且必须显式配置。字段如下：

```text
DemoAccount:0:Username
DemoAccount:0:Password
DemoAccount:0:DisplayName
DemoAccount:0:Role
DemoAccount:0:Department
DemoAccount:0:Hospital
DemoAccount:0:Scope
```

配置示例只展示命令结构，请使用本地测试值：

```powershell
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Username" "<本地测试工号>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Password" "<本地测试密码>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:DisplayName" "<本地显示名称>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Role" "<本地角色>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Department" "<本地科室>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Hospital" "<本地院区>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Scope" "<本地数据范围>"
```

生产环境不会启用该演示账号体系，应替换为院内统一身份认证。

## 构建

在解决方案目录执行：

```powershell
dotnet build .\SPDAgent.sln --configuration Debug
```

## 启动

先启动 API：

```powershell
dotnet run --project .\SPDAgentTest --launch-profile http
```

再启动 Web：

```powershell
dotnet run --project .\SPDAgent.Web --launch-profile http
```

浏览器访问 `http://localhost:5048`。未登录访问业务页面时会跳转到 `/login`。

## Web 数据链路

```text
Blazor 页面
  -> ISpdDataService
  -> HttpSpdDataService（typed HttpClient）
  -> X-Internal-Api-Key
  -> SPDAgentTest API
  -> EF Core / MySQL
```

约束：

- 页面只通过 `ISpdDataService` 获取数据。
- `HttpSpdDataService` 不包含仿真回退逻辑。
- 请求超时为 10 秒。
- 非 2xx 响应会解析 `ProblemDetails` 并显示受控中文错误。
- 看板与主布局会按固定周期刷新真实健康状态和数据。
- API 不可用时页面显示明确的错误或离线状态，不伪造业务数据。

## API 接口

除健康检查和登录外，API 均要求请求头：

```http
X-Internal-Api-Key: <InnerServiceKey>
```

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/health` | 匿名健康检查 |
| GET | `/api/health` | 匿名健康检查，供 Web 使用 |
| GET | `/api/consumables` | 耗材分页、搜索、分类与低库存筛选 |
| GET | `/api/consumables/{id}` | 按主键查询耗材 |
| POST | `/api/consumables` | 新增耗材主数据 |
| PUT | `/api/consumables/{id}` | 更新耗材主数据 |
| DELETE | `/api/consumables/{id}` | 软删除耗材主数据 |
| GET | `/api/dashboard` | 看板聚合数据 |
| GET | `/api/alerts` | 库存/效期预警及风险敞口 |
| GET | `/api/suppliers` | 供应商供货与履约概览 |
| GET | `/api/live-events` | 最近真实出入库事件 |

耗材列表默认 `page=1&pageSize=20`，`pageSize` 最大为 200。筛选和汇总在 API 端完成。

### 健康检查

健康检查允许匿名访问：

- API 与数据库均正常：HTTP 200，`status=healthy`。
- API 可访问但数据库不可用：HTTP 503，`status=degraded` 或 `unhealthy`。
- 响应体为 `HealthResponse` JSON，不使用 HTML 错误页。

## 安全说明

- 数据库连接字符串和内部 API Key 不写入 `appsettings.json`。
- Web 会话保存在 HttpOnly Cookie 中，有效期 8 小时，启用滑动过期。
- 内部 API Key 用于服务间认证，不代表最终用户授权；正式环境仍应传递院区/角色 Claim 并实施细粒度授权。
- 当前写接口尚未接入审计日志和角色权限矩阵，上线前必须补齐。
- 演示账号只用于开发联调，生产环境必须接入院内统一身份认证。
- 生产部署应启用 HTTPS，并为认证 Cookie 设置 `SecurePolicy = Always`。

## 手工联调

可使用 `SPDAgentTest.http` 验证：

- 健康检查匿名可访问。
- 业务接口无 Key 返回 401。
- 携带 Key 后看板、耗材、预警、供应商和事件接口返回 200。
- 写接口只提交非法数据验证 400，不执行真实写库。

Web 侧验收：

1. 使用 Development 演示账号登录。
2. 检查 `/`、`/consumables`、`/alerts`、`/suppliers` 均能加载。
3. 修改耗材关键词、分类、低库存和分页条件，确认结果来自 API。
4. 停止 API，刷新页面，确认显示数据源错误或离线状态且没有仿真数据回退。
