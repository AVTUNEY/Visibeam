namespace Visibeam.Storage;

public sealed class DatabaseOptions
{
    public const string Section = "Database";

    public string OwnerConnection { get; set; } = "";

    public string WebConnection { get; set; } = "";

    public string CollectorConnection { get; set; } = "";

    public bool MigrateOnStart { get; set; } = true;
}
