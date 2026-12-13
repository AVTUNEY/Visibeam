using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Demo;

internal static class DemoErrors
{
    private const string Script = "https://static.example/assets/app-4f9d2c1ab3.js";

    public static Weighted<DemoError> All { get; } = new(
    [
        (new("TypeError", "Cannot read properties of undefined (reading 'price')", Stack("TypeError", "formatPrice", "renderSummary", "update"), "summary"), 30),
        (new("ChunkLoadError", "Loading chunk 417 failed after 3 tries", Stack("ChunkLoadError", "loadChunk", "openPage"), "navigation"), 16),
        (new("NetworkError", "The request to /api/stock timed out after 8000 ms", Stack("NetworkError", "fetchStock", "refresh"), "network", IsHandled: true), 22),
        (new("QuotaExceededError", "The quota has been exceeded.", Stack("QuotaExceededError", "saveDraft", "onInput"), "storage", IsHandled: true, FirstDay: 90), 7),
        (new("RangeError", "Invalid time value", Stack("RangeError", "formatDate", "renderSchedule"), "dates", FirstDay: 21), 12),
        (new("SyntaxError", "Unexpected end of JSON input", Stack("SyntaxError", "parseAnswer", "loadProfile"), "network", FirstDay: 150, LastDay: 40), 9),
        (new("Error", "Script error.", null, "unknown"), 4),
    ]);

    private static string Stack(string name, params string[] functions) =>
        $"{name}\n{string.Join('\n', functions.Select(static (function, depth) => $"    at {function} ({Script}:{depth + 1}:{(depth + 3) * 411})"))}";
}
