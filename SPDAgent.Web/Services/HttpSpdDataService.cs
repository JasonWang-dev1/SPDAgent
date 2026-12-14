using System.Diagnostics;
using System.Net;
using System.Text.Json;
using SPDAgent.Contracts;
using SPDAgent.Web.Models;

namespace SPDAgent.Web.Services;

/// <summary>通过带内部 API Key 的 typed HttpClient 访问 SPD API。</summary>
public sealed class HttpSpdDataService : ISpdDataService
{
    private const string ApiKeyHeader = "X-Internal-Api-Key";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _client;
    private readonly string _apiKey;

    public HttpSpdDataService(HttpClient client, IConfiguration configuration)
    {
        _client = client;
        _apiKey = configuration["InternalApi:Key"]?.Trim() ?? string.Empty;
        if (_apiKey.Length == 0)
        {
            throw new InvalidOperationException(
                "未配置 InternalApi:Key。请通过 User Secrets 或环境变量 InternalApi__Key 提供内部 API 密钥。");
        }
    }

    public async Task<DashboardSnapshot> GetDashboardAsync(
        SpdRange range,
        long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        var query = $"api/dashboard?range={Uri.EscapeDataString(range.ToString())}{HospitalQuery(hospitalId)}";
        var response = await GetAsync<DashboardResponse>(query, cancellationToken);
        return SpdViewMapper.ToSnapshot(response);
    }

    public async Task<ConsumableListResponse> GetConsumablesAsync(
        string? keyword,
        string? category,
        bool lowStockOnly,
        int page,
        int pageSize,
        long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        var parameters = new List<string>
        {
            $"page={Math.Max(1, page)}",
            $"pageSize={Math.Clamp(pageSize, 1, 200)}",
            $"lowStockOnly={(lowStockOnly ? "true" : "false")}"
        };

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            parameters.Add($"keyword={Uri.EscapeDataString(keyword.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            parameters.Add($"category={Uri.EscapeDataString(category.Trim())}");
        }

        if (hospitalId.HasValue)
        {
            parameters.Add($"hospitalId={hospitalId.Value}");
        }

        return await GetAsync<ConsumableListResponse>(
            $"api/consumables?{string.Join('&', parameters)}",
            cancellationToken);
    }

    public async Task<AlertOverviewDto> GetAlertsAsync(
        long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<AlertOverviewDto>(
            $"api/alerts{HospitalQuery(hospitalId)}",
            cancellationToken);
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(
        long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<IReadOnlyList<SupplierDto>>(
            $"api/suppliers{HospitalQuery(hospitalId)}",
            cancellationToken);
    }

    public async Task<IReadOnlyList<LiveEventDto>> GetRecentEventsAsync(
        int limit = 12,
        long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        var query = $"?limit={Math.Clamp(limit, 1, 50)}";
        if (hospitalId.HasValue)
        {
            query += $"&hospitalId={hospitalId.Value}";
        }

        return await GetAsync<IReadOnlyList<LiveEventDto>>($"api/live-events{query}", cancellationToken);
    }

    public async Task<HealthResponse> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();
        using var request = CreateRequest("api/health");
        HttpResponseMessage response;
        try
        {
            response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SpdDataServiceException(
                $"SPD API 健康检查超时（{ElapsedMilliseconds(started)} ms）。",
                innerException: exception);
        }
        catch (HttpRequestException exception)
        {
            throw new SpdDataServiceException("无法连接 SPD API，请确认后端服务已启动。", innerException: exception);
        }

        using (response)
        {
            if (response.StatusCode is not HttpStatusCode.OK and not HttpStatusCode.ServiceUnavailable)
            {
                throw await CreateApiExceptionAsync(response, cancellationToken);
            }

            var health = await DeserializeAsync<HealthResponse>(response, cancellationToken);
            return health ?? throw new SpdDataServiceException("SPD API 健康检查返回了空响应。");
        }
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(path);
        HttpResponseMessage response;
        try
        {
            response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SpdDataServiceException("SPD API 请求超时，请稍后重试。", innerException: exception);
        }
        catch (HttpRequestException exception)
        {
            throw new SpdDataServiceException("无法连接 SPD API，请确认后端服务已启动。", innerException: exception);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateApiExceptionAsync(response, cancellationToken);
            }

            var result = await DeserializeAsync<T>(response, cancellationToken);
            return result ?? throw new SpdDataServiceException("SPD API 返回了空响应。");
        }
    }

    private HttpRequestMessage CreateRequest(string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation(ApiKeyHeader, _apiKey);
        return request;
    }

    private static async Task<T?> DeserializeAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }

    private static async Task<SpdDataServiceException> CreateApiExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var detail = await ReadProblemDetailAsync(response, cancellationToken);
        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "SPD API 拒绝了 Web 服务凭据，请检查 InternalApi:Key 配置。",
            HttpStatusCode.Forbidden => "当前 Web 服务无权访问该 SPD API。",
            HttpStatusCode.NotFound => "SPD API 未找到请求的资源。",
            _ when !string.IsNullOrWhiteSpace(detail) => detail,
            _ => $"SPD API 返回 HTTP {(int)response.StatusCode}。"
        };

        return new SpdDataServiceException(message, (int)response.StatusCode);
    }

    private static async Task<string?> ReadProblemDetailAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.TryGetProperty("detail", out var detail) && !string.IsNullOrWhiteSpace(detail.GetString()))
            {
                return detail.GetString();
            }

            if (root.TryGetProperty("title", out var title) && !string.IsNullOrWhiteSpace(title.GetString()))
            {
                return title.GetString();
            }
        }
        catch (JsonException)
        {
            // 非 JSON 错误页只返回一个受控提示，不向页面暴露原始 HTML。
        }

        return body.Length <= 240 ? body : null;
    }

    private static string HospitalQuery(long? hospitalId) =>
        hospitalId.HasValue ? $"?hospitalId={hospitalId.Value}" : string.Empty;

    private static long ElapsedMilliseconds(long started) =>
        (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
}