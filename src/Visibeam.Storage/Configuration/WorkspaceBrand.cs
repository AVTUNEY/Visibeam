namespace Visibeam.Storage.Configuration;

public sealed class WorkspaceBrand
{
    public Guid WorkspaceId { get; init; }

    public Guid Version { get; set; }

    public byte[]? Logo { get; set; }

    public string? LogoType { get; set; }

    public string? Accent { get; set; }

    public string? Domain { get; set; }

    public required string DomainToken { get; set; }

    public DateTimeOffset? DomainVerifiedAt { get; set; }

    public bool UsesDomain { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}
