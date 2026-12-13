namespace Visibeam.Storage.Accounts;

public sealed record SignInOutcome(SignInStep Step, string? Token)
{
    public static SignInOutcome Refused { get; } = new(SignInStep.Refused, null);
}
