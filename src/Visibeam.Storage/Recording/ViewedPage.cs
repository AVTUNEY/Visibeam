namespace Visibeam.Storage.Recording;

internal sealed record ViewedPage(Guid WorkspaceId, Guid SessionId, Guid VisitId, string Path);
