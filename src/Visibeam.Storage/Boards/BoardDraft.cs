using Visibeam.Domain.Boards;

namespace Visibeam.Storage.Boards;

public sealed record BoardDraft(string Name, string Description, BoardLayout Layout);
