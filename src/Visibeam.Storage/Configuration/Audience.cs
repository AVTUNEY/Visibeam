using Visibeam.Domain.Audiences;

namespace Visibeam.Storage.Configuration;

public sealed class Audience
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid SiteId { get; init; }

    public AudienceKind Kind { get; init; }

    public required string Name { get; set; }

    public required AudienceDefinition Definition { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
