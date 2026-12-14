using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SPDAgent.Contracts;
using SPDAgent.Web.Models;

namespace SPDAgent.Web.Services;

/// <summary>通过带内部 API Key 的 typed HttpClient 访问 SPD API。</summary>
public sealed class HttpSpdDataService : ISpdDataService
{
    private const string ApiKeyHeader = "X-Internal-Api-Key";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly IReadOnlyDictionary<string, string[]> EmptyFieldErrors =
        new Dictionary<string, string[]>();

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
        var query = $"api/dashboard?range={Uri.EscapeDataString(range.ToString())}{HospitalQuery(hospitalId, '&')}";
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

    public async Task<IReadOnlyList<HospitalOptionDto>> GetHospitalOptionsAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<IReadOnlyList<HospitalOptionDto>>(
            "api/consumables/hospitals",
            cancellationToken);
    }

    public async Task<IReadOnlyList<SupplierOptionDto>> GetSupplierOptionsAsync(
        long hospitalId,
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<IReadOnlyList<SupplierOptionDto>>(
            $"api/suppliers/options?hospitalId={hospitalId}",
            cancellationToken);
    }

    public async Task<ConsumableDto> CreateConsumableAsync(
        CreateConsumableRequest request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = CreateRequest(HttpMethod.Post, "api/consumables");
        httpRequest.Content = JsonContent.Create(request, options: JsonOptions);
        return await SendAsync<ConsumableDto>(httpRequest, cancellationToken);
    }

    public async Task<UpdateConsumableRequest> GetConsumableForEditAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<UpdateConsumableRequest>(
            $"api/consumables/{id}/edit",
            cancellationToken);
    }

    public async Task<ConsumableDto> UpdateConsumableAsync(
        long id,
        UpdateConsumableRequest request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = CreateRequest(HttpMethod.Put, $"api/consumables/{id}");
        httpRequest.Content = JsonContent.Create(request, options: JsonOptions);
        return await SendAsync<ConsumableDto>(httpRequest, cancellationToken);
    }

    public async Task DeleteConsumableAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = CreateRequest(HttpMethod.Delete, $"api/consumables/{id}");
        await SendNoContentAsync(httpRequest, cancellationToken);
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
        using var request = CreateRequest(HttpMethod.Get, "api/health");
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
        using var request = CreateRequest(HttpMethod.Get, path);
        return await SendAsync<T>(request, cancellationToken);
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await SendRequestAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response, cancellationToken);
        }

        var result = await DeserializeAsync<T>(response, cancellationToken);
        return result ?? throw new SpdDataServiceException("SPD API 返回了空响应。");
    }

    private async Task SendNoContentAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await SendRequestAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateApiExceptionAsync(response, cancellationToken);
        }
    }

    private async Task<HttpResponseMessage> SendRequestAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SpdDataServiceException("SPD API 请求超时，请稍后重试。", innerException: exception);
        }
        catch (HttpRequestException exception)
        {
            throw new SpdDataServiceException("无法连接 SPD API，请确认后端服务已启动。", innerException: exception);
        }
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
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
        var problem = await ReadProblemAsync(response, cancellationToken);
        var firstFieldError = problem.FieldErrors.Values
            .SelectMany(messages => messages)
            .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));

        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "SPD API 拒绝了 Web 服务凭据，请检查 InternalApi:Key 配置。",
            HttpStatusCode.Forbidden => "当前 Web 服务无权访问该 SPD API。",
            HttpStatusCode.BadRequest when !string.IsNullOrWhiteSpace(firstFieldError) => firstFieldError,
            HttpStatusCode.NotFound when !string.IsNullOrWhiteSpace(problem.Detail) => problem.Detail,
            _ when !string.IsNullOrWhiteSpace(problem.Detail) => problem.Detail,
            _ when !string.IsNullOrWhiteSpace(problem.Title) => problem.Title,
            _ => $"SPD API 返回 HTTP {(int)response.StatusCode}。"
        };

        return new SpdDataServiceException(
            message!,
            (int)response.StatusCode,
            fieldErrors: problem.FieldErrors);
    }

    private static async Task<ApiProblem> ReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            return new ApiProblem(null, null, EmptyFieldErrors);
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var detail = ReadString(root, "detail");
            var title = ReadString(root, "title");
            var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

            if (root.TryGetProperty("errors", out var errorsElement)
                && errorsElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in errorsElement.EnumerateObject())
                {
                    var messages = property.Value.ValueKind switch
                    {
                        JsonValueKind.Array => property.Value.EnumerateArray()
                            .Where(item => item.ValueKind == JsonValueKind.String)
                            .Select(item => item.GetString())
                            .Where(item => !string.IsNullOrWhiteSpace(item))
                            .Select(item => item!)
                            .ToArray(),
                        JsonValueKind.String when !string.IsNullOrWhiteSpace(property.Value.GetString()) =>
                            [property.Value.GetString()!],
                        _ => []
                    };

                    if (messages.Length > 0)
                    {
                        errors[property.Name] = messages;
                    }
                }
            }

            return new ApiProblem(detail, title, errors);
        }
        catch (JsonException)
        {
            // 非 JSON 错误页只返回一个受控提示，不向页面暴露原始 HTML。
            return new ApiProblem(body.Length <= 240 ? body : null, null, EmptyFieldErrors);
        }
    }

    private static string? ReadString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value)
        && value.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;

    private static string HospitalQuery(long? hospitalId, char separator = '?') =>
        hospitalId.HasValue ? $"{separator}hospitalId={hospitalId.Value}" : string.Empty;

    private static long ElapsedMilliseconds(long started) =>
        (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;

    private sealed record ApiProblem(
        string? Detail,
        string? Title,
        IReadOnlyDictionary<string, string[]> FieldErrors);
}
