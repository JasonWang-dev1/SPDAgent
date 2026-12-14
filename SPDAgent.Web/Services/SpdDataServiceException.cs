namespace SPDAgent.Web.Services;

/// <summary>Web 访问 SPD API 失败时抛出的可展示异常。</summary>
public sealed class SpdDataServiceException : Exception
{
    public SpdDataServiceException(string message, int? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    public int? StatusCode { get; }
}