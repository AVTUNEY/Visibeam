namespace Visibeam.Storage;

public sealed class DatabaseOptions
{
    public const string Section = "Database";

    public string OwnerConnection { get; init; } = "";

    public string WebConnection { get; init; } = "";

    public string CollectorConnection { get; init; } = "";

    public bool MigrateOnStart { get; init; } = true;
}
