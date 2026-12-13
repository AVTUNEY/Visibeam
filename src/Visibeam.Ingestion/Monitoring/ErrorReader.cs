using System.Text.Json;
using Visibeam.Domain.Monitoring;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Monitoring;

internal static class ErrorReader
{
    private const string StandardName = "Error";

    public static ErrorReport? Read(ErrorPayload? payload, Guid siteId)
    {
        if (payload is null || (string.IsNullOrWhiteSpace(payload.Name) && string.IsNullOrWhiteSpace(payload.Message)))
        {
            return null;
        }

        var name = SecretText.Clean(payload.Name?.Trim(), ErrorLengths.Name) ?? StandardName;
        var message = SecretText.Clean(payload.Message?.Trim(), ErrorLengths.Message) ?? "";
        var stack = SecretText.Clean(payload.Stack, ErrorLengths.Stack);
        var frames = StackReader.Read(stack);
        return new()
        {
            IssueId = IssueIdentity.Create(siteId, name, message, frames, Fingerprint(payload.Fingerprint)),
            Name = name,
            Message = message,
            Stack = stack,
            Frames = frames,
            Tags = Tags(payload.Tags),
            IsHandled = payload.Handled ?? false,
            Release = SecretText.Clean(payload.Release?.Trim(), ErrorLengths.Release),
            Environment = SecretText.Clean(payload.Environment?.Trim(), ErrorLengths.Environment),
        };
    }

    public static PageDetails WithoutSecrets(PageDetails page) => page with
    {
        Path = SecretText.Clean(page.Path, Domain.Events.FieldLengths.Url) ?? "/",
        Title = SecretText.Clean(page.Title, Domain.Events.FieldLengths.Title),
        Query = null,
        ReferrerPath = null,
        ReferrerQuery = null,
    };

    private static List<ErrorTag> Tags(JsonElement? source)
    {
        var tags = new List<ErrorTag>();
        if (source is not { ValueKind: JsonValueKind.Object } members)
        {
            return tags;
        }

        foreach (var member in members.EnumerateObject())
        {
            if (tags.Count == ErrorLengths.Tags)
            {
                break;
            }

            if (Text(member.Value) is { } value && SecretText.Clean(member.Name, ErrorLengths.TagKey) is { } key && !SecretText.IsSecretName(key))
            {
                tags.Add(new(key, SecretText.Clean(value, ErrorLengths.TagValue) ?? ""));
            }
        }

        return tags;
    }

    private static List<string> Fingerprint(JsonElement? source)
    {
        var parts = new List<string>();
        if (source is not { ValueKind: JsonValueKind.Array } items)
        {
            return parts;
        }

        foreach (var item in items.EnumerateArray())
        {
            if (parts.Count < ErrorLengths.FingerprintParts && Text(item) is { Length: > 0 } text)
            {
                parts.Add(text[..Math.Min(text.Length, ErrorLengths.FingerprintPart)]);
            }
        }

        return parts;
    }

    private static string? Text(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
        _ => null,
    };
}
