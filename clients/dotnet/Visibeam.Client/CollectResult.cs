namespace Visibeam.Client;

public sealed record CollectResult(string Status, string? Code = null, string? Message = null)
{
    public bool IsStored => Status == "stored";
}
