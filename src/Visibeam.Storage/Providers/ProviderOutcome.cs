using Visibeam.Storage.Accounts;

namespace Visibeam.Storage.Providers;

public sealed record ProviderOutcome(ProviderProblem Problem, SignInOutcome SignIn);
