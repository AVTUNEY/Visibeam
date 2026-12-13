namespace Visibeam.Storage.Configuration;

public sealed class RefusedInvitation
{
    public Guid InvitationId { get; set; }

    public Guid WorkspaceId { get; set; }

    public Guid PersonId { get; set; }
}
