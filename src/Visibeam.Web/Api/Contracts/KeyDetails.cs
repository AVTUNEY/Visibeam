using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record KeyDetails(string Person, Guid? PersonId, string KeyName, bool MayChange, IReadOnlyList<WorkspaceDetails> Workspaces);
