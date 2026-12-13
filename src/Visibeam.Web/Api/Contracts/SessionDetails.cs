using Visibeam.Analytics.Sessions;

namespace Visibeam.Web.Api.Contracts;

internal sealed record SessionDetails(SessionProfile Profile, IReadOnlyList<PropertyValue> Properties, LinkedSessions Linked);
