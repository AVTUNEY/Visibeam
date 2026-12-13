using ModelContextProtocol;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Tools;

internal static class ToolChoice
{
    public static Code<T>? Read<T>(string name, string? text)
        where T : struct, Enum => string.IsNullOrEmpty(text)
        ? null
        : Code<T>.TryParse(text, null, out var code) ? code : throw new McpException(ReportRules.InvalidChoice(name, text, Codes.All(typeof(T))).Detail);
}
