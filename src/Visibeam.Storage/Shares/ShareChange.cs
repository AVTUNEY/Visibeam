using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Shares;

public sealed record ShareChange(Share? Share, ShareProblem Problem);
