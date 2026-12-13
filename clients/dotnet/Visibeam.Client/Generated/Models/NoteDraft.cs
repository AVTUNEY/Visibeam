namespace Visibeam.Client;

public sealed record NoteDraft
{
    public required string Text { get; init; }

    public required DateOnly Day { get; init; }

    public TimeOnly? Time { get; init; }

    public string? Zone { get; init; }
}
