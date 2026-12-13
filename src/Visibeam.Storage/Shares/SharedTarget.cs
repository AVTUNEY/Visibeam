using Visibeam.Domain.Sharing;
using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Shares;

public sealed record SharedTarget(SharedKind Kind, Guid Id)
{
    public static SharedTarget Site(Guid id) => new(SharedKind.Site, id);

    public static SharedTarget Board(Guid id) => new(SharedKind.Board, id);

    internal IQueryable<Share> Of(IQueryable<Share> shares) =>
        Kind == SharedKind.Site ? shares.Where(share => share.SiteId == Id) : shares.Where(share => share.BoardId == Id);
}
