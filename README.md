# SPDAgent · 医用耗材供应链智能决策平台

SPDAgent 是一个面向院内 SPD 耗材供应链场景的前后端分离演示项目。系统使用 ASP.NET Core Web API 提供耗材、库存、预警、供应商和出入库事件数据，Blazor Interactive Server 负责页面展示与交互，EF Core 访问 MySQL 数据库。

> 本仓库中的院区、人员、耗材、库存与出入库数据均为开发环境演示数据，不包含真实患者信息或生产环境数据。

## 功能概览

- **智能决策概览**：出入库金额、平均周转天数、库存与效期预警、耗材分类占比、科室排行、库存作业热力图和实时事件。
- **耗材档案管理**：分页查询、按名称/品牌/编码/供应商/注册证搜索、分类筛选、低库存筛选、新增、编辑回填与软删除。
- **库存与效期预警**：按缺货、低库存、近效期、已过期等规则聚合风险，并展示建议库存与覆盖情况。
- **供应商协同**：展示供货金额占比、在院品规数、延迟次数与履约状态。
- **登录与访问控制**：开发环境使用 HttpOnly Cookie 登录，业务页面要求登录后访问。
- **前后端分离**：Web 通过 typed HttpClient 和内部 API Key 调用后端，不直接访问数据库。

## 演示截图

### 登录页面

![登录页面](docs/screenshots/01-login.png)

### 智能决策概览

![智能决策概览](docs/screenshots/02-dashboard.png)

![库存作业与预警概览](docs/screenshots/03-dashboard-operations.png)

### 耗材档案管理

![耗材档案管理](docs/screenshots/04-consumables.png)

![新增耗材](docs/screenshots/05-consumable-create.png)

![编辑耗材](docs/screenshots/06-consumable-edit.png)

### 库存与效期预警

![库存与效期预警](docs/screenshots/07-alerts.png)

### 供应商履约协同

![供应商协同](docs/screenshots/08-suppliers.png)

## 解决方案结构

```text
SPDAgent/
├─ SPDAgent.Contracts/   前后端共享 DTO、查询条件和枚举
├─ SPDAgentTest/         ASP.NET Core Web API、EF Core、MySQL 数据访问
├─ SPDAgent.Web/         Blazor Interactive Server 前端
├─ docs/screenshots/     演示截图
└─ SPDAgent.sln          解决方案文件
```

## 技术栈

- .NET 8
- ASP.NET Core Web API
- Blazor Interactive Server
- Entity Framework Core 8 + Pomelo MySQL Provider
- MySQL 8.x
- Cookie Authentication + 内部 API Key 认证
- Swagger / OpenAPI（仅 Development）

## 本地运行

### 环境要求

- .NET 8 SDK 或兼容的更高版本 SDK
- MySQL 8.x，并已准备 `spd_jason_db` 数据库及现有表结构
- 可访问数据库的网络环境

项目不会在启动时自动建库或执行数据库迁移。

### 1. 配置 API 密钥与数据库连接

敏感配置使用 .NET User Secrets 或环境变量提供，不写入仓库。以下仅为配置命令结构：

```powershell
dotnet user-secrets --project .\SPDAgentTest set "ConnectionStrings:SPDDb" "<MySQL 连接字符串>"
dotnet user-secrets --project .\SPDAgentTest set "InternalApi:Key" "<内部服务密钥>"
```

### 2. 配置 Web 端

Web 需要与 API 相同的内部服务密钥。开发环境登录账号同样通过 User Secrets 配置：

```powershell
dotnet user-secrets --project .\SPDAgent.Web set "InternalApi:Key" "<与 API 相同的内部服务密钥>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Username" "<本地测试工号>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Password" "<本地测试密码>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:DisplayName" "<本地显示名称>"
dotnet user-secrets --project .\SPDAgent.Web set "DemoAccount:0:Role" "<本地角色>"
```

完整配置字段及说明见 [SPDAgentTest/README.md](SPDAgentTest/README.md)。

### 3. 启动 API

```powershell
dotnet run --project .\SPDAgentTest --launch-profile http
```

- API：`http://localhost:5161`
- Swagger：`http://localhost:5161/swagger`
- 健康检查：`http://localhost:5161/health`

### 4. 启动 Web

```powershell
dotnet run --project .\SPDAgent.Web --launch-profile http
```

浏览器访问 `http://localhost:5048`。未登录访问业务页面时会跳转到 `/login`。

## 开发演示数据

仅在 `Development` 环境且 `DemoData:Enabled=true` 时，API 会尝试执行幂等演示数据初始化：

- 已有基础业务数据时自动跳过，不覆盖、不重复插入。
- 包含院区、科室、人员、供应商、耗材、库存批次、UDI、成本、供应链与出入库记录。
- 覆盖正常库存、低库存、缺货、近效期和已过期等演示场景。
- 生产环境不得启用演示账号与演示数据初始化。

## 数据链路

```text
Blazor 页面
  -> ISpdDataService
  -> HttpSpdDataService（typed HttpClient）
  -> X-Internal-Api-Key
  -> SPDAgentTest API
  -> EF Core / MySQL
```

页面只通过 `ISpdDataService` 访问数据，不直接连接数据库。API 不可用时页面显示明确错误状态，不回退到本地仿真业务数据。

## 主要 API

除健康检查外，API 请求需要携带 `X-Internal-Api-Key` 请求头。

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/health` | 匿名健康检查与数据库可用性 |
| GET | `/api/consumables` | 耗材分页、搜索、分类与低库存筛选 |
| GET | `/api/consumables/{id}` | 查询耗材详情 |
| GET | `/api/consumables/{id}/edit` | 查询编辑回填数据 |
| GET | `/api/consumables/hospitals` | 院区下拉选项 |
| POST | `/api/consumables` | 新增耗材主数据 |
| PUT | `/api/consumables/{id}` | 更新耗材主数据 |
| DELETE | `/api/consumables/{id}` | 软删除耗材主数据 |
| GET | `/api/suppliers/options` | 按院区获取供应商下拉选项 |
| GET | `/api/dashboard` | 智能概览聚合数据 |
| GET | `/api/alerts` | 库存与效期预警 |
| GET | `/api/suppliers` | 供应商协同数据 |
| GET | `/api/live-events` | 最近出入库事件 |

## 构建

```powershell
dotnet build .\SPDAgent.sln
```

## 安全说明

- 数据库连接字符串、内部 API Key 和开发登录口令仅保存在本机 User Secrets 或环境变量中。
- 开发账号体系仅在 `Development` 环境启用，生产环境应接入院内统一身份认证。
- 耗材删除采用 `IsDeleted` 软删除，不直接物理删除业务记录。
- 正式部署应启用 HTTPS，并为认证 Cookie 配置 `SecurePolicy = Always`。
