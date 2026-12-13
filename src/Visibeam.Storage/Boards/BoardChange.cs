using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Boards;

public sealed record BoardChange(Board? Board, BoardProblem Problem);
