using System.Text.Json;

namespace Visibeam.Web.Api;

internal sealed class CodeNaming : JsonNamingPolicy
{
    public override string ConvertName(string name) => name.ToLowerInvariant();
}
