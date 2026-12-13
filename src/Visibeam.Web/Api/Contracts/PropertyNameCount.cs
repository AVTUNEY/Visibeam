using Visibeam.Domain.Events;

namespace Visibeam.Web.Api.Contracts;

internal sealed record PropertyNameCount(string Property, string Name, PropertyKind Kind, long Count);
