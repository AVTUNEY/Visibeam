using Visibeam.Domain.Boards;

namespace Visibeam.Storage.Configuration;

public sealed class Board
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid? PersonId { get; init; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    public required BoardLayout Layout { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
