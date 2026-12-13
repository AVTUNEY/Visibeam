using System.Text.Json;

namespace Visibeam.Web.Api;

internal static class Codes
{
    public static JsonNamingPolicy Policy { get; } = new CodeNaming();

    public static string Of<T>(T value)
        where T : struct, Enum => Policy.ConvertName(value.ToString());

    public static string[] All(Type type) => [.. Enum.GetNames(type).Select(Policy.ConvertName)];
}
