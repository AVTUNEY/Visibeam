using Visibeam.Domain.Events;

namespace Visibeam.Storage.Events;

internal readonly record struct PropertyRow(PlacedEvent Placed, EventProperty Property, short Position);
