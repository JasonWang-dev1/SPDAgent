namespace SPDAgent.Web.Services;

/// <summary>Web 访问 SPD API 失败时抛出的可展示异常。</summary>
public sealed class SpdDataServiceException : Exception
{
    private static readonly IReadOnlyDictionary<string, string[]> EmptyFieldErrors =
        new Dictionary<string, string[]>();

    public SpdDataServiceException(
        string message,
        int? statusCode = null,
        Exception? innerException = null,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        FieldErrors = fieldErrors ?? EmptyFieldErrors;
    }

    public int? StatusCode { get; }

    /// <summary>ASP.NET ValidationProblemDetails 返回的字段级错误。</summary>
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; }
}