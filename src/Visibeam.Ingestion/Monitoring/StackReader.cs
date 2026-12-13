using System.Globalization;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Ingestion.Monitoring;

internal static class StackReader
{
    private const string CallPrefix = "at ";
    private const string AsyncPrefix = "async ";

    public static List<ErrorFrame> Read(string? stack)
    {
        var frames = new List<ErrorFrame>();
        foreach (var range in stack.AsSpan().Split('\n'))
        {
            if (frames.Count >= ErrorLengths.Frames)
            {
                break;
            }

            if (ReadFrame(stack.AsSpan()[range].Trim()) is { } frame)
            {
                frames.Add(frame);
            }
        }

        return frames;
    }

    private static ErrorFrame? ReadFrame(ReadOnlySpan<char> line)
    {
        var isCall = line.StartsWith(CallPrefix, StringComparison.Ordinal);
        line = (isCall ? line[CallPrefix.Length..] : line).TrimEnd(')');
        if (!TryTakeNumber(ref line, out var column) || !TryTakeNumber(ref line, out var row))
        {
            return null;
        }

        var function = ReadOnlySpan<char>.Empty;
        var split = isCall ? line.LastIndexOf(" (") : line.IndexOf('@');
        if (split >= 0)
        {
            function = line[..split];
            line = line[(split + (isCall ? " (" : "@").Length)..];
        }
        else if (!isCall && !line.Contains("://", StringComparison.Ordinal) && !line.StartsWith('/'))
        {
            return null;
        }

        line = line.StartsWith(AsyncPrefix, StringComparison.Ordinal) ? line[AsyncPrefix.Length..] : line;
        function = function.StartsWith(AsyncPrefix, StringComparison.Ordinal) ? function[AsyncPrefix.Length..] : function;
        line = line.TrimStart('(');
        return line.IsEmpty ? null : new(Cut(line, ErrorLengths.File)!, Cut(function.Trim(), ErrorLengths.Function), row, column);
    }

    private static bool TryTakeNumber(ref ReadOnlySpan<char> line, out int number)
    {
        number = 0;
        var colon = line.LastIndexOf(':');
        if (colon <= 0 || !int.TryParse(line[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out number))
        {
            return false;
        }

        line = line[..colon];
        return true;
    }

    private static string? Cut(ReadOnlySpan<char> text, int limit) =>
        text.IsEmpty ? null : Domain.Text.SafeText.Clean(text.ToString(), limit);
}
