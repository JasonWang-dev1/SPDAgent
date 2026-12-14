namespace SPDAgent.Web.Models;

/// <summary>实时监控事件</summary>
/// <param name="At">发生时间</param>
/// <param name="Kind">事件类型</param>
/// <param name="Title">事件标题</param>
/// <param name="Detail">事件详情</param>
/// <param name="Severity">级别</param>
public record LiveEvent(DateTime At, string Kind, string Title, string Detail, AlertSeverity Severity);
